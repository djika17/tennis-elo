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
        var ratings = new Dictionary<int, EloRating>();
        var history = new Dictionary<(int, string), EloRating>();

        foreach (var match in InPlayingOrder(matches.Where(m => m.CountsForElo())))
        {
            var date = GetDate(match);
            var winner = ratings.GetValueOrDefault(match.WinnerId) ?? NewPlayer(match.WinnerId, date);
            var loser = ratings.GetValueOrDefault(match.LoserId) ?? NewPlayer(match.LoserId, date);

            var (winnerRating, loserRating) = EloCalculator.Update(
                winner.Rating, winner.MatchesPlayed, loser.Rating, loser.MatchesPlayed);

            // Each match replaces the previous one of the same tournament: only the last one stays in the history.
            ratings[winner.PlayerId] = history[(winner.PlayerId, match.TournamentId)] = AfterMatch(winner, winnerRating, date);
            ratings[loser.PlayerId] = history[(loser.PlayerId, match.TournamentId)] = AfterMatch(loser, loserRating, date);
        }

        return new EloResult(ratings.Values, history);
    }

    /// <summary>
    /// Same computation as if the matches on the other surfaces, or on an unknown one, did not exist:
    /// every player starts from the initial rating on each surface.
    /// </summary>
    public static EloResult ComputeForSurface(IEnumerable<Match> matches, Surface surface) =>
        Compute(matches.Where(m => GetTournament(m).Surface == surface));

    private static EloRating AfterMatch(EloRating previous, double rating, DateOnly date)
    {
        var matchesPlayed = previous.MatchesPlayed + 1;
        var peak = previous.Peak;

        // Strictly higher: when the same rating is reached again, the first date is kept.
        if (matchesPlayed > MatchesBeforePeak && (peak is null || rating > peak.Rating))
        {
            peak = new EloPeak(rating, date);
        }

        return new EloRating(previous.PlayerId, rating, matchesPlayed, date, peak);
    }

    /// <summary>
    /// The source only gives the start date of the tournament, and its match numbers sometimes contradict
    /// the rounds, so the round comes first. The order of tournaments starting on the same day is arbitrary,
    /// but always the same.
    /// </summary>
    private static IEnumerable<Match> InPlayingOrder(IEnumerable<Match> matches) =>
        matches
            .OrderBy(GetDate)
            .ThenBy(m => m.TournamentId, StringComparer.Ordinal)
            .ThenBy(m => m.Round)
            .ThenBy(m => m.MatchNumber);

    private static DateOnly GetDate(Match match) => GetTournament(match).StartDate;

    private static Tournament GetTournament(Match match) =>
        match.Tournament
        ?? throw new ArgumentException($"The tournament of match {match.TournamentId}/{match.MatchNumber} is not loaded.");

    private static EloRating NewPlayer(int playerId, DateOnly date) =>
        new(playerId, EloCalculator.InitialRating, 0, date, null);
}
