using TennisElo.Core.Matches;
using TennisElo.Core.Tournaments;

namespace TennisElo.Core.Elo;

/// <summary>Computes the Elo rating of every player, overall or on one surface, by replaying the matches in order.</summary>
public static class EloRatingEngine
{
    /// <summary>
    /// Surfaces with their own rating, as on Tennis Abstract. Carpet is left out: it is no longer used on
    /// the tour (last match in the data: February 2017). Its matches still count in the overall rating.
    /// </summary>
    public static readonly IReadOnlyList<Surface> RatedSurfaces = [Surface.Hard, Surface.Clay, Surface.Grass];

    /// <summary>
    /// The first matches do not count for the career peak: a single win can then bring more than 100 points,
    /// so the rating is still a rough estimate.
    /// </summary>
    public const int MatchesBeforePeak = 20;

    /// <summary>
    /// Returns the overall rating of every player with at least one counted match, and its history. The matches
    /// can be given in any order, but their <see cref="Match.Tournament"/> must be loaded.
    /// </summary>
    public static EloResult Compute(IEnumerable<Match> matches)
    {
        var table = new EloTable();
        var history = new Dictionary<(int, string), EloRating>();

        foreach (var match in GetCountedMatchesInOrder(matches))
        {
            var (winner, loser) = table.Apply(match, GetDate(match));

            // Each match replaces the previous one of the same tournament: only the last one stays in the history.
            history[(winner.PlayerId, match.TournamentId)] = winner;
            history[(loser.PlayerId, match.TournamentId)] = loser;
        }

        return new EloResult(table.Ratings, history);
    }

    /// <summary>
    /// Same computation as if the matches on the other surfaces, or on an unknown one, did not exist:
    /// every player starts from the initial rating on each surface.
    /// </summary>
    public static EloResult ComputeForSurface(IEnumerable<Match> matches, Surface surface) =>
        Compute(matches.Where(m => GetTournament(m).Surface == surface));

    /// <summary>
    /// Matches that count for Elo, in playing order. The source only gives the start date of the tournament,
    /// and its match numbers sometimes contradict the rounds, so the round comes first. The order of tournaments
    /// starting on the same day is arbitrary, but always the same.
    /// </summary>
    internal static IEnumerable<Match> GetCountedMatchesInOrder(IEnumerable<Match> matches) =>
        matches
            .Where(m => m.CountsForElo())
            .OrderBy(GetDate)
            .ThenBy(m => m.TournamentId, StringComparer.Ordinal)
            .ThenBy(m => m.Round)
            .ThenBy(m => m.MatchNumber);

    private static DateOnly GetDate(Match match) => GetTournament(match).StartDate;

    private static Tournament GetTournament(Match match) =>
        match.Tournament
        ?? throw new ArgumentException($"The tournament of match {match.TournamentId}/{match.MatchNumber} is not loaded.");
}
