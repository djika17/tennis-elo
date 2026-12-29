using TennisElo.Core.Players;
using TennisElo.Core.Tournaments;

namespace TennisElo.Core.Elo;

/// <summary>
/// Stored Elo rating of a player computed only from the matches on one surface: one row per player and
/// rated surface with at least one counted match. Derived from the matches and replaced after each
/// import, like <see cref="PlayerRating"/>.
/// </summary>
public class PlayerSurfaceRating
{
    public required int PlayerId { get; init; }

    public Player? Player { get; init; }

    public required Surface Surface { get; init; }

    /// <summary>Raw surface rating, not blended with the overall rating.</summary>
    public required double Rating { get; init; }

    /// <summary>Number of matches on this surface that count for Elo.</summary>
    public required int MatchesPlayed { get; init; }

    /// <summary>Start of the tournament of the last counted match on this surface.</summary>
    public required DateOnly LastTournamentDate { get; init; }

    /// <summary>
    /// Highest rating of the career on this surface, not blended with the overall rating. Null when the player has too few matches: see <see cref="EloRatingEngine.MatchesBeforePeak"/>.
    /// </summary>
    public double? PeakRating { get; init; }

    /// <summary>Start of the tournament where the peak was first reached. Null like <see cref="PeakRating"/>.</summary>
    public DateOnly? PeakTournamentDate { get; init; }
}
