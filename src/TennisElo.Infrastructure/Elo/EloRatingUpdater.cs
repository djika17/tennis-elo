using Microsoft.EntityFrameworkCore;
using TennisElo.Core.Elo;
using TennisElo.Infrastructure.Persistence;

namespace TennisElo.Infrastructure.Elo;

/// <summary>
/// Computes all ratings, overall and by surface, and their history again from the stored matches. Updating only
/// the new matches would be wrong as soon as an old match is corrected, because every later rating depends on it.
/// </summary>
public class EloRatingUpdater(TennisEloDbContext context)
{
    /// <summary>Replaces the stored ratings and returns the number of players with an overall rating.</summary>
    public async Task<int> UpdateAsync(CancellationToken cancellationToken = default)
    {
        // Identity resolution: matches of the same tournament share one Tournament object.
        var matches = await context.Matches
            .AsNoTrackingWithIdentityResolution()
            .Include(m => m.Tournament)
            .ToListAsync(cancellationToken);

        var overall = EloRatingEngine.Compute(matches);
        var bySurface = EloRatingEngine.RatedSurfaces
            .ToDictionary(surface => surface, surface => EloRatingEngine.ComputeForSurface(matches, surface));

        var ratings = overall.Ratings
            .Select(r => new PlayerRating
            {
                PlayerId = r.PlayerId,
                Rating = r.Rating,
                MatchesPlayed = r.MatchesPlayed,
                LastTournamentDate = r.LastTournamentDate,
                PeakRating = r.Peak?.Rating,
                PeakTournamentDate = r.Peak?.TournamentDate
            })
            .ToList();

        var surfaceRatings = bySurface
            .SelectMany(result => result.Value.Ratings
                .Select(r => new PlayerSurfaceRating
                {
                    PlayerId = r.PlayerId,
                    Surface = result.Key,
                    Rating = r.Rating,
                    MatchesPlayed = r.MatchesPlayed,
                    LastTournamentDate = r.LastTournamentDate,
                    PeakRating = r.Peak?.Rating,
                    PeakTournamentDate = r.Peak?.TournamentDate
                }))
            .ToList();

        // A tournament has a single surface, so a player and a tournament are found in one surface history at most.
        var surfaceHistory = bySurface.Values
            .SelectMany(result => result.History)
            .ToDictionary(e => e.Key, e => e.Value);

        var history = overall.History
            .Select(e =>
            {
                var onSurface = surfaceHistory.GetValueOrDefault(e.Key);
                return new PlayerRatingHistoryEntry
                {
                    PlayerId = e.Key.PlayerId,
                    TournamentId = e.Key.TournamentId,
                    Rating = e.Value.Rating,
                    MatchesPlayed = e.Value.MatchesPlayed,
                    SurfaceRating = onSurface?.Rating,
                    SurfaceMatchesPlayed = onSurface?.MatchesPlayed
                };
            })
            .ToList();

        // A single transaction: the API sees the old ratings or the new ones, never an empty table
        // or overall and surface ratings that do not match.
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await context.PlayerRatings.ExecuteDeleteAsync(cancellationToken);
        await context.PlayerSurfaceRatings.ExecuteDeleteAsync(cancellationToken);
        await context.PlayerRatingHistory.ExecuteDeleteAsync(cancellationToken);
        context.PlayerRatings.AddRange(ratings);
        context.PlayerSurfaceRatings.AddRange(surfaceRatings);
        context.PlayerRatingHistory.AddRange(history);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        context.ChangeTracker.Clear();

        return ratings.Count;
    }
}
