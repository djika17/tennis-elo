using Microsoft.EntityFrameworkCore;
using TennisElo.Core.Matches;
using TennisElo.Infrastructure.Persistence;

namespace TennisElo.Api.HeadToHead;

public class HeadToHeadService(TennisEloDbContext context)
{
    /// <summary>
    /// Counts the wins of two players against each other, or returns null if one of them does not exist.
    /// Walkovers and abandoned matches are left out, but every retirement counts: unlike the Elo rule
    /// (<see cref="Match.CountsForElo"/>), the question is who won, not what the match says about their level.
    /// </summary>
    public async Task<HeadToHeadResponse?> GetHeadToHeadAsync(
        int playerId,
        int opponentId,
        CancellationToken cancellationToken)
    {
        var players = await context.Players
            .Where(p => p.Id == playerId || p.Id == opponentId)
            .Select(p => new { p.Id, p.FirstName, p.LastName })
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        if (!players.TryGetValue(playerId, out var player) || !players.TryGetValue(opponentId, out var opponent))
        {
            return null;
        }

        var surfaces = await context.Matches
            .Where(m => (m.WinnerId == playerId && m.LoserId == opponentId)
                || (m.WinnerId == opponentId && m.LoserId == playerId))
            .Where(m => m.Outcome != MatchOutcome.Walkover && m.Outcome != MatchOutcome.Abandoned)
            .GroupBy(m => m.Tournament!.Surface)
            .Select(g => new HeadToHeadSurfaceResponse(
                g.Key,
                g.Count(m => m.WinnerId == playerId),
                g.Count(m => m.WinnerId == opponentId)))
            .ToListAsync(cancellationToken);

        return new HeadToHeadResponse(
            new HeadToHeadPlayerResponse(player.Id, player.FirstName, player.LastName, surfaces.Sum(s => s.PlayerWins)),
            new HeadToHeadPlayerResponse(opponent.Id, opponent.FirstName, opponent.LastName, surfaces.Sum(s => s.OpponentWins)),
            // Sorted here because surfaces are stored as text. The unknown surface comes last.
            [.. surfaces.OrderBy(s => s.Surface is null).ThenBy(s => s.Surface)]);
    }
}
