using TennisElo.Core.Matches;
using TennisElo.Core.Tournaments;

namespace TennisElo.Core.Elo;

/// <summary>A past match with the ratings of both players just before it.</summary>
public record PastMatch(int Season, int BestOf, PlayerStrength Winner, PlayerStrength Loser);

/// <summary>Quality of a set of predictions.</summary>
/// <param name="Brier">
/// Average of the squared gaps between the probability and the result. The lower the better: 0.25 for always saying 50%.
/// </param>
/// <param name="Accuracy">Share of matches won by the favourite, from 0 to 1.</param>
public record PredictionScore(int Matches, double Brier, double Accuracy);

/// <summary>Matches whose favourite had a similar probability: a calibrated model has two close averages.</summary>
/// <param name="Predicted">Average probability of the favourites.</param>
/// <param name="Actual">Share of these matches that the favourite really won.</param>
public record CalibrationGroup(int Matches, double Predicted, double Actual);

/// <summary>
/// Checks the predictions on past matches. The matches are replayed in order, and the ratings are read before
/// each result is applied: a prediction never uses the match it predicts, or a later one.
/// </summary>
public static class PredictionBacktest
{
    /// <summary>
    /// Returns the main tour matches from a season, without qualifying. Challengers and qualifying matches only
    /// change the ratings. The matches can be given in any order, but their tournament must be loaded.
    /// </summary>
    public static IReadOnlyList<PastMatch> Replay(IEnumerable<Match> matches, int firstSeason)
    {
        var overall = new EloTable();
        var bySurface = EloRatingEngine.RatedSurfaces.ToDictionary(surface => surface, _ => new EloTable());
        var pastMatches = new List<PastMatch>();

        foreach (var match in EloRatingEngine.GetCountedMatchesInOrder(matches))
        {
            var tournament = match.Tournament!;
            var onSurface = tournament.Surface is { } surface ? bySurface.GetValueOrDefault(surface) : null;

            if (tournament.Season >= firstSeason && IsMainTour(match, tournament))
            {
                pastMatches.Add(new PastMatch(
                    tournament.Season,
                    match.BestOf,
                    GetStrength(match.WinnerId, overall, onSurface),
                    GetStrength(match.LoserId, overall, onSurface)));
            }

            overall.Apply(match, tournament.StartDate);
            onSurface?.Apply(match, tournament.StartDate);
        }

        return pastMatches;
    }

    public static PredictionScore Score(IReadOnlyCollection<PastMatch> matches, WinProbabilityModel model)
    {
        var probabilities = matches.Select(m => PredictWinner(m, model)).ToList();

        return new PredictionScore(
            probabilities.Count,
            probabilities.Average(p => (1 - p) * (1 - p)),
            probabilities.Average(FavouriteWon));
    }

    /// <summary>Groups the matches by the probability of the favourite: 50-60%, 60-70%, and so on up to 90-100%.</summary>
    public static IReadOnlyList<CalibrationGroup> Calibrate(IEnumerable<PastMatch> matches, WinProbabilityModel model) =>
    [
        .. matches
            .Select(m => PredictWinner(m, model))
            .Select(p => (Favourite: Math.Max(p, 1 - p), Won: FavouriteWon(p)))
            .GroupBy(m => Math.Min((int)(m.Favourite * 10), 9))
            .OrderBy(g => g.Key)
            .Select(g => new CalibrationGroup(g.Count(), g.Average(m => m.Favourite), g.Average(m => m.Won)))
    ];

    private static double PredictWinner(PastMatch match, WinProbabilityModel model) =>
        model.Predict(match.Winner, match.Loser, match.BestOf);

    /// <summary>1 or 0, and 0.5 when there was no favourite.</summary>
    private static double FavouriteWon(double winnerProbability) => winnerProbability switch
    {
        > 0.5 => 1,
        < 0.5 => 0,
        _ => 0.5
    };

    private static PlayerStrength GetStrength(int playerId, EloTable overall, EloTable? onSurface) => new(
        overall.Find(playerId)?.Rating ?? EloCalculator.InitialRating,
        onSurface?.Find(playerId)?.Rating);

    private static bool IsMainTour(Match match, Tournament tournament) =>
        tournament.Level != TournamentLevel.Challenger
        && match.Round is not (Round.QualifyingRound1 or Round.QualifyingRound2 or Round.QualifyingRound3);
}
