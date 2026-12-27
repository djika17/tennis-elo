using TennisElo.Core.Matches;

namespace TennisElo.Core.Elo;

/// <summary>Computes the overall Elo rating of every player by replaying the matches in order.</summary>
public static class EloRatingEngine
{
    /// <summary>
    /// Returns one rating per player with at least one counted match. The matches can be given in any
    /// order, but their <see cref="Match.Tournament"/> must be loaded.
    /// </summary>
    public static IReadOnlyCollection<EloRating> Compute(IEnumerable<Match> matches)
    {
        var ratings = new Dictionary<int, EloRating>();

        foreach (var match in InPlayingOrder(matches.Where(m => m.CountsForElo())))
        {
            var date = GetDate(match);
            var winner = ratings.GetValueOrDefault(match.WinnerId) ?? NewPlayer(match.WinnerId, date);
            var loser = ratings.GetValueOrDefault(match.LoserId) ?? NewPlayer(match.LoserId, date);

            var (winnerRating, loserRating) = EloCalculator.Update(
                winner.Rating, winner.MatchesPlayed, loser.Rating, loser.MatchesPlayed);

            ratings[winner.PlayerId] = new EloRating(winner.PlayerId, winnerRating, winner.MatchesPlayed + 1, date);
            ratings[loser.PlayerId] = new EloRating(loser.PlayerId, loserRating, loser.MatchesPlayed + 1, date);
        }

        return ratings.Values;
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

    private static DateOnly GetDate(Match match) =>
        match.Tournament?.StartDate
        ?? throw new ArgumentException($"The tournament of match {match.TournamentId}/{match.MatchNumber} is not loaded.");

    private static EloRating NewPlayer(int playerId, DateOnly date) =>
        new(playerId, EloCalculator.InitialRating, 0, date);
}
