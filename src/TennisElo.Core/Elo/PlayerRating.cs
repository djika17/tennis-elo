using TennisElo.Core.Players;

namespace TennisElo.Core.Elo;

/// <summary>
/// Stored overall Elo rating of a player: one row per player with at least one counted match.
/// Derived from the matches and replaced after each import, so it must never be edited by hand.
/// It only holds the latest rating and the peak: see <see cref="PlayerRatingHistoryEntry"/> for the history.
/// </summary>
public class PlayerRating
{
    public required int PlayerId { get; init; }

    public Player? Player { get; init; }

    public required double Rating { get; init; }

    /// <summary>Number of matches that count for Elo, not of all matches.</summary>
    public required int MatchesPlayed { get; init; }

    /// <summary>Start of the tournament of the last counted match. Tells active players from the others.</summary>
    public required DateOnly LastTournamentDate { get; init; }

    /// <summary>
    /// Highest rating of the career. Null when the player has too few matches: see <see cref="EloRatingEngine.MatchesBeforePeak"/>.
    /// </summary>
    public double? PeakRating { get; init; }

    /// <summary>Start of the tournament where the peak was first reached. Null like <see cref="PeakRating"/>.</summary>
    public DateOnly? PeakTournamentDate { get; init; }
}
