using TennisElo.Core.Tournaments;

namespace TennisElo.Api.WinProbability;

/// <param name="Surface">Requested surface. Null when none was given.</param>
/// <param name="BestOf">Maximum number of sets of the match.</param>
/// <param name="UsesSurfaceRatings">
/// False without a surface, or when a player has no counted match on it: only the overall ratings are then used.
/// </param>
public record WinProbabilityResponse(
    Surface? Surface,
    int BestOf,
    bool UsesSurfaceRatings,
    WinProbabilityPlayerResponse Player,
    WinProbabilityPlayerResponse Opponent);

/// <param name="WinProbability">From 0 to 1. Null when no match of one of the players counts for Elo.</param>
/// <param name="OverallRating">Rating after the last counted match, with one decimal, even if the player has retired.</param>
/// <param name="SurfaceRating">Rating computed only from the matches on the requested surface.</param>
/// <param name="LastTournamentDate">Start of the tournament of the last counted match, on any surface.</param>
/// <param name="IsActive">
/// Whether the player played in the last 52 weeks of data. If not, the probability is less reliable: it assumes
/// that the player has kept the level of their last matches.
/// </param>
public record WinProbabilityPlayerResponse(
    int Id,
    string? FirstName,
    string? LastName,
    double? WinProbability,
    double? OverallRating,
    double? SurfaceRating,
    DateOnly? LastTournamentDate,
    bool IsActive);
