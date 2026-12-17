using TennisElo.Core.Statistics;

namespace TennisElo.Core.Tests.Statistics;

public class WinLossRecordTests
{
    [Theory]
    [InlineData(3, 1, 0.75)]
    [InlineData(2, 1, 0.6667)] // rounded to four decimals
    [InlineData(5, 0, 1.0)]
    [InlineData(0, 4, 0.0)]
    public void WinRate_WithMatches_ReturnsShareOfWins(int wins, int losses, double expected)
    {
        Assert.Equal(expected, new WinLossRecord(wins, losses).WinRate);
    }

    [Fact]
    public void WinRate_WithoutMatch_IsNull()
    {
        Assert.Null(new WinLossRecord(0, 0).WinRate);
    }

    [Fact]
    public void Sum_AddsWinsAndLosses()
    {
        Assert.Equal(new WinLossRecord(4, 6), WinLossRecord.Sum([new(1, 2), new(3, 4)]));
        Assert.Equal(new WinLossRecord(0, 0), WinLossRecord.Sum([]));
    }
}
