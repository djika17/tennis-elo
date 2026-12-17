using TennisElo.Core.Matches;

namespace TennisElo.Core.Tests.Matches;

public class ScoreParserTests
{
    [Theory]
    [InlineData("6-4 6-3", 2, 0)]
    [InlineData("7-6(5) 3-6 6-2", 2, 1)]
    [InlineData("6-4 3-6 [10-8]", 2, 1)]    // match tie-break
    [InlineData("4-3(5) 4-2 4-1", 3, 0)]    // short sets
    [InlineData("28-31 31-26", 1, 1)]       // old format, kept as completed
    public void Parse_CompletedMatch_CountsEverySet(string score, int winnerSets, int loserSets)
    {
        Assert.Equal(new ParsedScore(MatchOutcome.Completed, winnerSets, loserSets), ScoreParser.Parse(score));
    }

    [Theory]
    [InlineData("6-2 RET", 1, 0)]
    [InlineData("6-4 5-3 RET", 1, 0)]       // last set not finished
    [InlineData("6-4 0-5 RET", 1, 0)]
    [InlineData("4-6 7-6(4) RET", 1, 1)]
    [InlineData("6-4 5-7 8-7 RET", 1, 1)]   // no tie-break: 8-7 is not finished
    [InlineData("4-2 2-1 RET", 1, 0)]       // a set followed by another one is finished, even a short one
    [InlineData("4-1 RET", 0, 0)]
    [InlineData("RET", 0, 0)]
    public void Parse_Retirement_CountsOnlyFinishedSets(string score, int winnerSets, int loserSets)
    {
        Assert.Equal(new ParsedScore(MatchOutcome.Retired, winnerSets, loserSets), ScoreParser.Parse(score));
    }

    [Theory]
    [InlineData("6-4 DEF", MatchOutcome.Defaulted)]
    [InlineData("6-0 4-4 Def.", MatchOutcome.Defaulted)]
    [InlineData("7-5 1-3 Default", MatchOutcome.Defaulted)]
    [InlineData("6-1 1-4 ABD", MatchOutcome.Abandoned)]
    [InlineData("6-4 Played and abandoned", MatchOutcome.Abandoned)]
    [InlineData("6-3 2-2 Played and unfinished", MatchOutcome.Abandoned)]
    public void Parse_OtherEarlyEnding_ReturnsOutcomeAndFinishedSets(string score, MatchOutcome outcome)
    {
        Assert.Equal(new ParsedScore(outcome, 1, 0), ScoreParser.Parse(score));
    }

    [Theory]
    [InlineData("W/O")]
    [InlineData(" W/O")]
    [InlineData("Walkover")]
    public void Parse_Walkover_HasNoSets(string score)
    {
        Assert.Equal(new ParsedScore(MatchOutcome.Walkover, null, null), ScoreParser.Parse(score));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("UNK")]
    [InlineData("NA")]
    [InlineData("6-4 ?-?")]
    [InlineData("6-4 7-6 7-5?")]
    [InlineData("6-36-3")]
    [InlineData("6-0 2-2")]
    public void Parse_UnreadableScore_ReturnsUnknown(string? score)
    {
        Assert.Equal(new ParsedScore(MatchOutcome.Unknown, null, null), ScoreParser.Parse(score));
    }

    [Fact]
    public void Parse_RetirementWithUnreadableSet_KeepsOutcomeWithoutSets()
    {
        Assert.Equal(new ParsedScore(MatchOutcome.Retired, null, null), ScoreParser.Parse("6-4 ?-? RET"));
    }
}
