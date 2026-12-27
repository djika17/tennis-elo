namespace TennisElo.Core.Elo;

/// <summary>
/// Elo formulas for a single match. This is a reimplementation inspired by the method documented by
/// Tennis Abstract ("An Introduction to Tennis Elo"): starting rating, win probability, and a K-factor
/// that decreases with experience. That article does not give the constants of the K-factor: the ones
/// used here are attributed to FiveThirtyEight by secondary sources.
/// </summary>
public static class EloCalculator
{
    /// <summary>
    /// Rating before the first match, the same at every level. The number itself is arbitrary, because only
    /// the difference between ratings matters: 1200 instead of the usual 1500 keeps the ratings on a scale
    /// close to Tennis Abstract, which also uses a number in the low 1200s since it includes Challengers.
    /// Unlike Tennis Abstract, it does not depend on the level: on this data, a lower start for Challenger
    /// and qualifying players than for the others gave worse predictions.
    /// </summary>
    public const double InitialRating = 1200;

    /// <summary>Probability, from 0 to 1, that a player beats an opponent.</summary>
    public static double WinProbability(double rating, double opponentRating) =>
        1 / (1 + Math.Pow(10, (opponentRating - rating) / 400));

    /// <summary>
    /// Maximum number of points won or lost in a match. It decreases as the player plays more matches,
    /// because a rating based on many results is more reliable.
    /// </summary>
    /// <param name="matchesPlayed">Matches already counted, without the current one.</param>
    public static double KFactor(int matchesPlayed) => 250 / Math.Pow(matchesPlayed + 5, 0.4);

    /// <summary>
    /// Returns both ratings after a match. Each player has their own K-factor, so the winner does not
    /// always gain what the loser loses.
    /// </summary>
    public static (double Winner, double Loser) Update(
        double winnerRating,
        int winnerMatchesPlayed,
        double loserRating,
        int loserMatchesPlayed)
    {
        // The less expected the result, the larger the change.
        var surprise = 1 - WinProbability(winnerRating, loserRating);

        return (
            winnerRating + KFactor(winnerMatchesPlayed) * surprise,
            loserRating - KFactor(loserMatchesPlayed) * surprise);
    }
}
