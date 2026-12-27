using Microsoft.EntityFrameworkCore;
using TennisElo.Core.Elo;
using TennisElo.Infrastructure.Persistence;

namespace TennisElo.Infrastructure.Elo;

/// <summary>
/// Computes all ratings again from the stored matches. Updating only the new matches would be wrong
/// as soon as an old match is corrected, because every later rating depends on it.
/// </summary>
public class EloRatingUpdater(TennisEloDbContext context)
{
    /// <summary>Replaces the stored ratings and returns the number of rated players.</summary>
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
                LastTournamentDate = r.LastTournamentDate
            })
            .ToList();

        // A single transaction: the API sees the old ratings or the new ones, never an empty table.
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await context.PlayerRatings.ExecuteDeleteAsync(cancellationToken);
        context.PlayerRatings.AddRange(ratings);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        context.ChangeTracker.Clear();

        return ratings.Count;
    }
}
