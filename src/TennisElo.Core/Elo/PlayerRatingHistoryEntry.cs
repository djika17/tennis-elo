using TennisElo.Core.Players;
using TennisElo.Core.Tournaments;

namespace TennisElo.Core.Elo;

/// <summary>
/// Stored Elo ratings of a player at the end of a tournament: one row per player and tournament with at least
/// one counted match. Not one per match, because the source only gives the start date of the tournament.
/// A tournament has a single surface, so both ratings fit in one row. Derived from the matches and replaced
/// after each import, like <see cref="PlayerRating"/>.
/// </summary>
public class PlayerRatingHistoryEntry
{
    public required int PlayerId { get; init; }

    public Player? Player { get; init; }

    public required string TournamentId { get; init; }

    public Tournament? Tournament { get; init; }

    /// <summary>Overall rating.</summary>
    public required double Rating { get; init; }

    /// <summary>Number of matches that count for Elo, since the start of the career.</summary>
    public required int MatchesPlayed { get; init; }

    /// <summary>
    /// Rating on the surface of the tournament, not blended with the overall rating. Null when the surface has
    /// no rating (carpet) or is unknown.
    /// </summary>
    public double? SurfaceRating { get; init; }

    /// <summary>Same as <see cref="MatchesPlayed"/>, on the surface. Null like <see cref="SurfaceRating"/>.</summary>
    public int? SurfaceMatchesPlayed { get; init; }
}
