using TennisElo.Core.Elo;

namespace TennisElo.Core.Tests.Elo;

public class EloCalculatorTests
{
    [Theory]
    [InlineData(1500, 1500, 0.5)]
    [InlineData(1900, 1500, 0.9091)] // 400 points ahead: 10 chances out of 11
    [InlineData(1500, 1900, 0.0909)]
    [InlineData(2203, 1947, 0.8136)] // Nadal - Shapovalov, example given by Tennis Abstract (81.4%)
    public void WinProbability_DependsOnRatingDifference(double rating, double opponentRating, double expected)
    {
        Assert.Equal(expected, EloCalculator.WinProbability(rating, opponentRating), 4);
    }

    [Theory]
    [InlineData(0, 131.3264)]
    [InlineData(27, 62.5)]     // 32^0.4 = 4
    [InlineData(1019, 15.625)] // 1024^0.4 = 16
    public void KFactor_DecreasesWithExperience(int matchesPlayed, double expected)
    {
        Assert.Equal(expected, EloCalculator.KFactor(matchesPlayed), 4);
    }

    [Fact]
    public void Update_ExpectedWin_ChangesRatingsLittle()
    {
        var (winner, loser) = EloCalculator.Update(1900, 27, 1500, 27);

        Assert.Equal(1905.6818, winner, 4); // 62.5 * 1/11
        Assert.Equal(1494.3182, loser, 4);
    }

    [Fact]
    public void Update_UpsetWin_ChangesRatingsALot()
    {
        var (winner, loser) = EloCalculator.Update(1500, 27, 1900, 27);

        Assert.Equal(1556.8182, winner, 4); // 62.5 * 10/11
        Assert.Equal(1843.1818, loser, 4);
    }

    [Fact]
    public void Update_NewPlayerBeatsExperiencedPlayer_NewPlayerMovesMore()
    {
        var (winner, loser) = EloCalculator.Update(1500, 0, 1500, 1019);

        Assert.Equal(1565.6632, winner, 4); // 131.3264 / 2
        Assert.Equal(1492.1875, loser, 4);  // 15.625 / 2
    }
}
