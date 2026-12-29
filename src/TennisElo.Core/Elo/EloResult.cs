namespace TennisElo.Core.Elo;

/// <summary>Ratings obtained by replaying a set of matches.</summary>
/// <param name="Ratings">One rating per player, after their last counted match.</param>
/// <param name="History">Rating of each player after their last counted match of each tournament.</param>
public record EloResult(
    IReadOnlyCollection<EloRating> Ratings,
    IReadOnlyDictionary<(int PlayerId, string TournamentId), EloRating> History);
