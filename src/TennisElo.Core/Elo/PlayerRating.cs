using TennisElo.Core.Players;

namespace TennisElo.Core.Elo;

/// <summary>
/// Stored overall Elo rating of a player: one row per player with at least one counted match.
/// Derived from the matches and replaced after each import, so it must never be edited by hand.
/// It only holds the latest rating, not its history.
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
}
