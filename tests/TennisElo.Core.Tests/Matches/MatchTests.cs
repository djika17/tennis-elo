using TennisElo.Core.Matches;

namespace TennisElo.Core.Tests.Matches;

public class MatchTests
{
    [Fact]
    public void CountsForElo_CompletedMatch_ReturnsTrue()
    {
        Assert.True(CreateMatch(MatchOutcome.Completed, 2, 1).CountsForElo());
    }

    [Theory]
    [InlineData(MatchOutcome.Walkover, null, null)]
    [InlineData(MatchOutcome.Abandoned, 1, 0)]
    [InlineData(MatchOutcome.Unknown, null, null)]
    public void CountsForElo_MatchWithoutSportingResult_ReturnsFalse(MatchOutcome outcome, int? winnerSets, int? loserSets)
    {
        Assert.False(CreateMatch(outcome, winnerSets, loserSets).CountsForElo());
    }

    [Theory]
    [InlineData(1, 0, true)]      // 6-2 RET: one finished set is enough
    [InlineData(1, 1, true)]      // 4-6 7-5 RET: level in sets
    [InlineData(2, 1, true)]      // 6-4 3-6 6-2 1-0 RET
    [InlineData(0, 0, false)]     // 4-1 RET: no finished set
    [InlineData(0, 1, false)]     // 4-6 5-0 RET: the winner was behind in sets
    [InlineData(1, 2, false)]     // 1-6 6-3 3-6 4-4 RET
    [InlineData(null, null, false)] // score could not be interpreted
    public void CountsForElo_RetirementOrDefault_DependsOnFinishedSets(int? winnerSets, int? loserSets, bool expected)
    {
        Assert.Equal(expected, CreateMatch(MatchOutcome.Retired, winnerSets, loserSets).CountsForElo());
        Assert.Equal(expected, CreateMatch(MatchOutcome.Defaulted, winnerSets, loserSets).CountsForElo());
    }

    private static Match CreateMatch(MatchOutcome outcome, int? winnerSets, int? loserSets) => new()
    {
        TournamentId = "2026-520",
        MatchNumber = 1,
        Round = Round.Final,
        WinnerId = 1,
        LoserId = 2,
        BestOf = 5,
        Outcome = outcome,
        WinnerSets = winnerSets,
        LoserSets = loserSets
    };
}
