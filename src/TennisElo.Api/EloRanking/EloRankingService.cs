using Microsoft.EntityFrameworkCore;
using TennisElo.Api.Common;
using TennisElo.Core.Elo;
using TennisElo.Core.Tournaments;
using TennisElo.Infrastructure.Persistence;

namespace TennisElo.Api.EloRanking;

public class EloRankingService(TennisEloDbContext context)
{
    /// <summary>A player is active if they played during the last 52 weeks of data.</summary>
    private const int ActiveDays = 52 * 7;

    /// <summary>
    /// Share of the surface rating in a surface ranking; the rest is the overall rating. Tennis Abstract
    /// found that a 50/50 blend predicts matches best on every surface.
    /// </summary>
    private const double SurfaceWeight = 0.5;

    public async Task<EloRankingResponse> GetRankingAsync(
        Surface? surface,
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

        // The database blends and sorts, so that only one page is read.
        var rows = surface is null
            ? ratings.Select(r => new RankingRow { Overall = r, OnSurface = null, Rating = r.Rating })
            : ratings.Join(
                context.PlayerSurfaceRatings.Where(s => s.Surface == surface),
                r => r.PlayerId,
                s => s.PlayerId,
                (r, s) => new RankingRow
                {
                    Overall = r,
                    OnSurface = s,
                    Rating = SurfaceWeight * s.Rating + (1 - SurfaceWeight) * r.Rating
                });

        var result = await rows
            .OrderByDescending(r => r.Rating)
            .ThenBy(r => r.Overall.PlayerId)
            .Select(r => new
            {
                r.Overall.PlayerId,
                r.Overall.Player!.FirstName,
                r.Overall.Player.LastName,
                r.Overall.Player.CountryCode,
                r.Rating,
                r.Overall.MatchesPlayed,
                r.Overall.LastTournamentDate,
                OverallRating = r.Overall.Rating,
                SurfaceRating = (double?)r.OnSurface!.Rating,
                SurfaceMatchesPlayed = (int?)r.OnSurface.MatchesPlayed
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
                r.LastTournamentDate,
                r.SurfaceRating is { } surfaceRating && r.SurfaceMatchesPlayed is { } surfaceMatches
                    ? new SurfaceDetailsResponse(Math.Round(r.OverallRating, 1), Math.Round(surfaceRating, 1), surfaceMatches)
                    : null))
            .ToList();

        return new EloRankingResponse(surface, latestDate, items, page, pageSize, result.TotalCount);
    }

    private class RankingRow
    {
        public required PlayerRating Overall { get; init; }

        public required PlayerSurfaceRating? OnSurface { get; init; }

        /// <summary>Rating used to rank the player.</summary>
        public required double Rating { get; init; }
    }
}
