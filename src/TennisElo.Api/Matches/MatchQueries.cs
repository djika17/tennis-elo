using TennisElo.Core.Matches;

namespace TennisElo.Api.Matches;

public static class MatchQueries
{
    /// <summary>
    /// Keeps the matches that count as a win and a loss. Walkovers and abandoned matches are left out,
    /// but every retirement counts: unlike the Elo rule (<see cref="Match.CountsForElo"/>), the question
    /// is who won, not what the match says about the level of the players.
    /// </summary>
    public static IQueryable<Match> WhereCountsAsResult(this IQueryable<Match> matches) =>
        matches.Where(m => m.Outcome != MatchOutcome.Walkover && m.Outcome != MatchOutcome.Abandoned);
}
