namespace TennisElo.Core.Matches;

/// <summary>Result of reading a score. Set counts are null when they could not be determined.</summary>
public record ParsedScore(MatchOutcome Outcome, int? WinnerSets, int? LoserSets);
