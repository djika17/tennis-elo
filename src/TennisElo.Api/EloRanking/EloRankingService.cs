using Microsoft.EntityFrameworkCore;
using TennisElo.Api.Common;
using TennisElo.Core.Elo;
using TennisElo.Infrastructure.Persistence;

namespace TennisElo.Api.EloRanking;

public class EloRankingService(TennisEloDbContext context)
{
    /// <summary>A player is active if they played during the last 52 weeks of data.</summary>
    private const int ActiveDays = 52 * 7;

    public async Task<EloRankingResponse> GetRankingAsync(
        bool includeInactive,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        // The data is not live: activity is measured from its latest tournament, not from today.
        var latestDate = await context.PlayerRatings
            .MaxAsync(r => (DateOnly?)r.LastTournamentDate, cancellationToken);

        IQueryable<PlayerRating> ratings = context.PlayerRatings;
        if (!includeInactive && latestDate is { } latest)
        {
            var activeSince = latest.AddDays(-ActiveDays);
            ratings = ratings.Where(r => r.LastTournamentDate >= activeSince);
        }

        var result = await ratings
            .OrderByDescending(r => r.Rating)
            .ThenBy(r => r.PlayerId)
            .Select(r => new
            {
                r.PlayerId,
                r.Player!.FirstName,
                r.Player.LastName,
                r.Player.CountryCode,
                r.Rating,
                r.MatchesPlayed,
                r.LastTournamentDate
            })
            .ToPagedResponseAsync(page, pageSize, cancellationToken);

        var firstRank = (page - 1) * pageSize + 1;
        var items = result.Items
            .Select((r, index) => new RankedPlayerResponse(
                firstRank + index,
                r.PlayerId,
                r.FirstName,
                r.LastName,
                r.CountryCode,
                Math.Round(r.Rating, 1),
                r.MatchesPlayed,
                r.LastTournamentDate))
            .ToList();

        return new EloRankingResponse(latestDate, items, page, pageSize, result.TotalCount);
    }
}
