namespace TennisElo.Core.Elo;

/// <summary>
/// Ratings of a player at a given time. Not tied to the current rating: it can also be the one before an old match.
/// </summary>
/// <param name="Surface">Rating on the surface of the match. Null without a surface, or without a match on it.</param>
public record PlayerStrength(double Overall, double? Surface);
