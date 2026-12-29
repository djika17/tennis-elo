using TennisElo.Core.Tournaments;

namespace TennisElo.Api.PlayerElo;

/// <param name="Overall">Rating from the matches on all surfaces. Null when no match of the player counts for Elo.</param>
/// <param name="Surfaces">One rating per surface (Hard, Clay, Grass) with at least one counted match.</param>
public record PlayerEloResponse(
    int PlayerId,
    string? FirstName,
    string? LastName,
    EloResponse? Overall,
    IReadOnlyList<SurfaceEloResponse> Surfaces);

/// <param name="Elo">
/// Computed only from the matches on the surface. The surface ranking uses another number: the average of
/// this rating and the overall one.
/// </param>
public record SurfaceEloResponse(Surface Surface, EloResponse Elo);

/// <param name="Rating">Rating after the last counted match, with one decimal.</param>
/// <param name="MatchesPlayed">Number of matches that count for Elo. The fewer, the less reliable the rating.</param>
/// <param name="LastTournamentDate">Start of the tournament of the last counted match.</param>
/// <param name="Peak">Highest rating of the career. Null when the player has 20 counted matches or fewer.</param>
public record EloResponse(double Rating, int MatchesPlayed, DateOnly LastTournamentDate, EloPeakResponse? Peak);

/// <param name="Rating">Highest rating after a match, with one decimal.</param>
/// <param name="TournamentDate">Start of the tournament where it was first reached, not the day of the match.</param>
public record EloPeakResponse(double Rating, DateOnly TournamentDate);
