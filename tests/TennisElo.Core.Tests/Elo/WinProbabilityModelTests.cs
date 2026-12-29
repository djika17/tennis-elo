using TennisElo.Core.Elo;

namespace TennisElo.Core.Tests.Elo;

public class WinProbabilityModelTests
{
    private static readonly WinProbabilityModel Model = WinProbabilityModel.Default;

    [Theory]
    [InlineData(5, 0.7597)] // 200 points: 1 / (1 + 10^(-200/400))
    [InlineData(3, 0.7153)] // 200 x 0.8 = 160 points
    public void Predict_BestOf_ShorterMatchIsLessCertain(int bestOf, double expected)
    {
        Assert.Equal(expected, Model.Predict(new(2000, null), new(1800, null), bestOf), 4);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(5)]
    public void Predict_BothSides_AddUpToOne(int bestOf)
    {
        PlayerStrength player = new(2100, 1900), opponent = new(1950, 2050);

        Assert.Equal(1, Model.Predict(player, opponent, bestOf) + Model.Predict(opponent, player, bestOf), 10);
        Assert.Equal(0.5, Model.Predict(player, player, bestOf), 10);
    }

    [Fact]
    public void Predict_WithSurface_UsesHalfOfEachRating()
    {
        // Averages: 1900 and 1700. The overall ratings alone would give 50%.
        Assert.Equal(0.7597, Model.Predict(new(1800, 2000), new(1800, 1600), 5), 4);
    }

    [Fact]
    public void Predict_OnePlayerWithoutSurfaceRating_OnlyUsesOverallRatings()
    {
        PlayerStrength player = new(2000, 1500), opponent = new(1800, null);

        Assert.False(WinProbabilityModel.UsesSurface(player, opponent));
        Assert.Equal(0.7597, Model.Predict(player, opponent, 5), 4);
    }
}
