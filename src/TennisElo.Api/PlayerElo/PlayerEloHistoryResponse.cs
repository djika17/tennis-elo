using TennisElo.Core.Tournaments;

namespace TennisElo.Api.PlayerElo;

/// <param name="Surface">Surface of the filter. Null when every tournament is included.</param>
/// <param name="Points">One point per tournament with at least one counted match, from the oldest.</param>
public record PlayerEloHistoryResponse(
    int PlayerId,
    string? FirstName,
    string? LastName,
    Surface? Surface,
    IReadOnlyList<EloHistoryPointResponse> Points);

/// <summary>Ratings after the last counted match of the player in a tournament, with one decimal.</summary>
/// <param name="Surface">Surface of the tournament. Null when the source does not know it.</param>
/// <param name="Rating">Overall rating.</param>
/// <param name="MatchesPlayed">Counted matches since the start of the career. The fewer, the less reliable the rating.</param>
/// <param name="SurfaceRating">
/// Rating computed only from the matches on the surface of the tournament. Null on carpet or on an unknown surface.
/// </param>
/// <param name="SurfaceMatchesPlayed">Counted matches on that surface since the start of the career.</param>
public record EloHistoryPointResponse(
    string TournamentId,
    string TournamentName,
    DateOnly StartDate,
    Surface? Surface,
    double Rating,
    int MatchesPlayed,
    double? SurfaceRating,
    int? SurfaceMatchesPlayed);
