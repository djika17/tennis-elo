using TennisElo.Core.Matches;
using TennisElo.Core.Tournaments;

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

    /// <summary>
    /// Keeps the main draws of the main tour: no Challenger, and no qualifying match, even at a Grand Slam.
    /// </summary>
    public static IQueryable<Match> WhereMainTour(this IQueryable<Match> matches) =>
        matches.Where(m => m.Tournament!.Level != TournamentLevel.Challenger
            && m.Round != Round.QualifyingRound1
            && m.Round != Round.QualifyingRound2
            && m.Round != Round.QualifyingRound3);
}
