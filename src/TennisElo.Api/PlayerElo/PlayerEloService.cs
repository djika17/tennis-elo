using Microsoft.EntityFrameworkCore;
using TennisElo.Core.Tournaments;
using TennisElo.Infrastructure.Persistence;

namespace TennisElo.Api.PlayerElo;

public class PlayerEloService(TennisEloDbContext context)
{
    /// <summary>Returns the Elo ratings of a player, or null if the player does not exist.</summary>
    public async Task<PlayerEloResponse?> GetEloAsync(int playerId, CancellationToken cancellationToken)
    {
        var player = await context.Players
            .Where(p => p.Id == playerId)
            .Select(p => new { p.FirstName, p.LastName })
            .SingleOrDefaultAsync(cancellationToken);

        if (player is null)
        {
            return null;
        }

        var overall = await context.PlayerRatings
            .AsNoTracking()
            .SingleOrDefaultAsync(r => r.PlayerId == playerId, cancellationToken);
        var surfaces = await context.PlayerSurfaceRatings
            .AsNoTracking()
            .Where(r => r.PlayerId == playerId)
            .ToListAsync(cancellationToken);

        return new PlayerEloResponse(
            playerId,
            player.FirstName,
            player.LastName,
            overall is null
                ? null
                : ToResponse(overall.Rating, overall.MatchesPlayed, overall.LastTournamentDate, overall.PeakRating, overall.PeakTournamentDate),
            // Sorted here: the database stores surfaces as text and would sort them by name.
            [
                .. surfaces
                    .OrderBy(r => r.Surface)
                    .Select(r => new SurfaceEloResponse(
                        r.Surface,
                        ToResponse(r.Rating, r.MatchesPlayed, r.LastTournamentDate, r.PeakRating, r.PeakTournamentDate)))
            ]);
    }

    /// <summary>
    /// Returns the ratings of a player after each tournament, or null if the player does not exist. Not paged:
    /// a chart needs the whole career, and no player has more than a few hundred tournaments.
    /// </summary>
    public async Task<PlayerEloHistoryResponse?> GetHistoryAsync(
        int playerId,
        Surface? surface,
        CancellationToken cancellationToken)
    {
        var player = await context.Players
            .Where(p => p.Id == playerId)
            .Select(p => new { p.FirstName, p.LastName })
            .SingleOrDefaultAsync(cancellationToken);

        if (player is null)
        {
            return null;
        }

        var points = await context.PlayerRatingHistory
            .Where(e => e.PlayerId == playerId && (surface == null || e.Tournament!.Surface == surface))
            .Select(e => new EloHistoryPointResponse(
                e.TournamentId,
                e.Tournament!.Name,
                e.Tournament.StartDate,
                e.Tournament.Surface,
                Math.Round(e.Rating, 1),
                e.MatchesPlayed,
                e.SurfaceRating == null ? null : Math.Round(e.SurfaceRating.Value, 1),
                e.SurfaceMatchesPlayed))
            .ToListAsync(cancellationToken);

        return new PlayerEloHistoryResponse(
            playerId,
            player.FirstName,
            player.LastName,
            surface,
            // Sorted here, by matches played: the only order that always follows the computation, even when two
            // tournaments start on the same day.
            [.. points.OrderBy(p => p.MatchesPlayed)]);
    }

    private static EloResponse ToResponse(
        double rating,
        int matchesPlayed,
        DateOnly lastTournamentDate,
        double? peakRating,
        DateOnly? peakTournamentDate) =>
        new(
            Math.Round(rating, 1),
            matchesPlayed,
            lastTournamentDate,
            peakRating is { } peak && peakTournamentDate is { } peakDate
                ? new EloPeakResponse(Math.Round(peak, 1), peakDate)
                : null);
}
