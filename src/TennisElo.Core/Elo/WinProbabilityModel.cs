namespace TennisElo.Core.Elo;

/// <summary>
/// Turns the ratings of two players into a win probability. The two settings were chosen on the main tour
/// matches of 2013-2019 and checked on those of 2020-2026 (see <see cref="PredictionBacktest"/> and the README).
/// </summary>
/// <param name="SurfaceWeight">Share of the surface rating, from 0 to 1; the rest is the overall rating.</param>
/// <param name="BestOfThreeScale">
/// Factor applied to the rating gap in best-of-three matches. Below 1, because a shorter match leaves more room
/// for surprises. There is none for best of five: the one that was tested brought nothing on the later matches.
/// </param>
public record WinProbabilityModel(double SurfaceWeight, double BestOfThreeScale)
{
    /// <summary>
    /// Tennis Abstract found that a 50/50 blend predicts matches best. On this data, no other weight is clearly
    /// better. Also used by the surface ranking.
    /// </summary>
    public const double DefaultSurfaceWeight = 0.5;

    public static readonly WinProbabilityModel Default = new(DefaultSurfaceWeight, BestOfThreeScale: 0.8);

    /// <summary>
    /// Whether the surface ratings can be used. Both players need one: a blended rating and an overall rating
    /// are not on the same scale.
    /// </summary>
    public static bool UsesSurface(PlayerStrength player, PlayerStrength opponent) =>
        player.Surface is not null && opponent.Surface is not null;

    /// <summary>Probability, from 0 to 1, that the player beats the opponent.</summary>
    /// <param name="bestOf">Maximum number of sets: 3 or 5.</param>
    public double Predict(PlayerStrength player, PlayerStrength opponent, int bestOf)
    {
        var weight = UsesSurface(player, opponent) ? SurfaceWeight : 0;
        var gap = Blend(player, weight) - Blend(opponent, weight);

        return EloCalculator.WinProbability(bestOf == 3 ? gap * BestOfThreeScale : gap, 0);
    }

    private static double Blend(PlayerStrength player, double surfaceWeight) =>
        surfaceWeight * (player.Surface ?? 0) + (1 - surfaceWeight) * player.Overall;
}
