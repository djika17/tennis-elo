namespace TennisElo.Core.Elo;

/// <summary>Highest rating of a career.</summary>
/// <param name="TournamentDate">Start of the tournament where it was first reached: the source has no match dates.</param>
public record EloPeak(double Rating, DateOnly TournamentDate);
