namespace TennisElo.Core.Elo;

/// <summary>Rating of a player after all their counted matches.</summary>
/// <param name="MatchesPlayed">Number of matches that count for Elo, not of all matches.</param>
/// <param name="LastTournamentDate">Start of the tournament of the last counted match.</param>
/// <param name="Peak">Null until the player has more than <see cref="EloRatingEngine.MatchesBeforePeak"/> matches.</param>
public record EloRating(int PlayerId, double Rating, int MatchesPlayed, DateOnly LastTournamentDate, EloPeak? Peak);
