using Microsoft.EntityFrameworkCore;
using TennisElo.Core.Elo;
using TennisElo.Core.Tournaments;
using TennisElo.Infrastructure.Persistence;

namespace TennisElo.Api.WinProbability;

public class WinProbabilityService(TennisEloDbContext context)
{
    /// <summary>Returns the win probability of both players, or null if one of them does not exist.</summary>
    public async Task<WinProbabilityResponse?> GetWinProbabilityAsync(
        int playerId,
        int opponentId,
        Surface? surface,
        int bestOf,
        CancellationToken cancellationToken)
    {
        var rows = await context.Players
            .Where(p => p.Id == playerId || p.Id == opponentId)
            .Select(p => new PlayerRow(
                p.Id,
                p.FirstName,
                p.LastName,
                context.PlayerRatings.SingleOrDefault(r => r.PlayerId == p.Id),
                context.PlayerSurfaceRatings.SingleOrDefault(r => r.PlayerId == p.Id && r.Surface == surface)))
            .AsNoTracking()
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        if (!rows.TryGetValue(playerId, out var player) || !rows.TryGetValue(opponentId, out var opponent))
        {
            return null;
        }

        var latestDate = await context.PlayerRatings
            .MaxAsync(r => (DateOnly?)r.LastTournamentDate, cancellationToken);

        double? probability = null;
        var usesSurface = false;
        if (player.Strength is { } playerStrength && opponent.Strength is { } opponentStrength)
        {
            // Rounded before the subtraction, so that the two probabilities always add up to 1.
            probability = Math.Round(WinProbabilityModel.Default.Predict(playerStrength, opponentStrength, bestOf), 3);
            usesSurface = WinProbabilityModel.UsesSurface(playerStrength, opponentStrength);
        }

        return new WinProbabilityResponse(
            surface,
            bestOf,
            usesSurface,
            ToResponse(player, probability, latestDate),
            ToResponse(opponent, probability is { } p ? Math.Round(1 - p, 3) : null, latestDate));
    }

    private static WinProbabilityPlayerResponse ToResponse(PlayerRow player, double? probability, DateOnly? latestDate) =>
        new(
            player.Id,
            player.FirstName,
            player.LastName,
            probability,
            Round(player.Overall?.Rating),
            Round(player.OnSurface?.Rating),
            player.Overall?.LastTournamentDate,
            latestDate is { } latest && player.Overall?.LastTournamentDate >= PlayerActivity.GetActiveSince(latest));

    private static double? Round(double? rating) => rating is { } value ? Math.Round(value, 1) : null;

    private record PlayerRow(
        int Id,
        string? FirstName,
        string? LastName,
        PlayerRating? Overall,
        PlayerSurfaceRating? OnSurface)
    {
        public PlayerStrength? Strength => Overall is null ? null : new PlayerStrength(Overall.Rating, OnSurface?.Rating);
    }
}
