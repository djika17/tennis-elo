using TennisElo.Core.Matches;

namespace TennisElo.Core.Elo;

/// <summary>Current rating of every player while the matches are replayed one by one.</summary>
internal class EloTable
{
    private readonly Dictionary<int, EloRating> _ratings = [];

    public IReadOnlyCollection<EloRating> Ratings => _ratings.Values;

    /// <summary>Rating after the matches applied so far. Null when the player has none.</summary>
    public EloRating? Find(int playerId) => _ratings.GetValueOrDefault(playerId);

    /// <summary>Updates both players after a match, and returns their new ratings.</summary>
    public (EloRating Winner, EloRating Loser) Apply(Match match, DateOnly date)
    {
        var winner = Find(match.WinnerId) ?? NewPlayer(match.WinnerId, date);
        var loser = Find(match.LoserId) ?? NewPlayer(match.LoserId, date);

        var (winnerRating, loserRating) = EloCalculator.Update(
            winner.Rating, winner.MatchesPlayed, loser.Rating, loser.MatchesPlayed);

        return (
            _ratings[winner.PlayerId] = AfterMatch(winner, winnerRating, date),
            _ratings[loser.PlayerId] = AfterMatch(loser, loserRating, date));
    }

    private static EloRating AfterMatch(EloRating previous, double rating, DateOnly date)
    {
        var matchesPlayed = previous.MatchesPlayed + 1;
        var peak = previous.Peak;

        // Strictly higher: when the same rating is reached again, the first date is kept.
        if (matchesPlayed > EloRatingEngine.MatchesBeforePeak && (peak is null || rating > peak.Rating))
        {
            peak = new EloPeak(rating, date);
        }

        return new EloRating(previous.PlayerId, rating, matchesPlayed, date, peak);
    }

    private static EloRating NewPlayer(int playerId, DateOnly date) =>
        new(playerId, EloCalculator.InitialRating, 0, date, null);
}
