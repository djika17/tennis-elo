using Microsoft.EntityFrameworkCore;
using TennisElo.Core.Elo;
using TennisElo.Infrastructure.Persistence;

namespace TennisElo.Infrastructure.Elo;

/// <summary>
/// Computes all ratings, overall and by surface, again from the stored matches. Updating only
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

        var ratings = EloRatingEngine.Compute(matches)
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

        var surfaceRatings = EloRatingEngine.RatedSurfaces
            .SelectMany(surface => EloRatingEngine.ComputeForSurface(matches, surface)
                .Select(r => new PlayerSurfaceRating
                {
                    PlayerId = r.PlayerId,
                    Surface = surface,
                    Rating = r.Rating,
                    MatchesPlayed = r.MatchesPlayed,
                    LastTournamentDate = r.LastTournamentDate,
                    PeakRating = r.Peak?.Rating,
                    PeakTournamentDate = r.Peak?.TournamentDate
                }))
            .ToList();

        // A single transaction: the API sees the old ratings or the new ones, never an empty table
        // or overall and surface ratings that do not match.
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await context.PlayerRatings.ExecuteDeleteAsync(cancellationToken);
        await context.PlayerSurfaceRatings.ExecuteDeleteAsync(cancellationToken);
        context.PlayerRatings.AddRange(ratings);
        context.PlayerSurfaceRatings.AddRange(surfaceRatings);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        context.ChangeTracker.Clear();

        return ratings.Count;
    }
}
