using Microsoft.EntityFrameworkCore;
using TennisElo.Api.Matches;
using TennisElo.Core.Statistics;
using TennisElo.Core.Tournaments;
using TennisElo.Infrastructure.Persistence;

namespace TennisElo.Api.PlayerStats;

public class PlayerStatsService(TennisEloDbContext context)
{
    /// <summary>Returns the career record of a player, or null if the player does not exist.</summary>
    public async Task<PlayerStatsResponse?> GetStatsAsync(
        int playerId,
        bool includeChallengers,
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

        var matches = includeChallengers ? context.Matches : context.Matches.WhereMainTour();

        // The database counts once, by season and surface. Every total below is a sum of these few rows.
        var rows = await matches
            .Where(m => m.WinnerId == playerId || m.LoserId == playerId)
            .WhereCountsAsResult()
            .GroupBy(m => new { m.Tournament!.Season, m.Tournament.Surface })
            .Select(g => new StatsRow(
                g.Key.Season,
                g.Key.Surface,
                new WinLossRecord(g.Count(m => m.WinnerId == playerId), g.Count(m => m.LoserId == playerId))))
            .ToListAsync(cancellationToken);

        var seasons = rows
            .GroupBy(r => r.Season)
            .OrderByDescending(g => g.Key)
            .Select(g => new SeasonStatsResponse(g.Key, Sum(g), BySurface(g)))
            .ToList();

        return new PlayerStatsResponse(
            playerId, player.FirstName, player.LastName, Sum(rows), BySurface(rows), seasons);
    }

    private static List<SurfaceStatsResponse> BySurface(IEnumerable<StatsRow> rows) =>
    [
        .. rows
            .GroupBy(r => r.Surface)
            // The unknown surface comes last.
            .OrderBy(g => g.Key is null)
            .ThenBy(g => g.Key)
            .Select(g => new SurfaceStatsResponse(g.Key, Sum(g)))
    ];

    private static WinLossRecord Sum(IEnumerable<StatsRow> rows) => WinLossRecord.Sum(rows.Select(r => r.Record));

    private record StatsRow(int Season, Surface? Surface, WinLossRecord Record);
}
