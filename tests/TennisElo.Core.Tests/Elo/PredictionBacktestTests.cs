using TennisElo.Core.Elo;
using TennisElo.Core.Matches;
using TennisElo.Core.Tournaments;

namespace TennisElo.Core.Tests.Elo;

public class PredictionBacktestTests
{
    private const int Alice = 1;
    private const int Bob = 2;

    private static readonly WinProbabilityModel Model = WinProbabilityModel.Default;

    private static readonly Tournament Rome = CreateTournament("2024-416", 2024, Surface.Clay);
    private static readonly Tournament Paris = CreateTournament("2025-520", 2025, Surface.Clay);

    [Fact]
    public void Replay_FirstMatch_StartsFromInitialRatings()
    {
        var match = Assert.Single(PredictionBacktest.Replay([CreateMatch(Rome, Alice, Bob)], 2024));

        // The ratings after the match would be 1266 and 1134.
        Assert.Equal(new PastMatch(2024, 3, new PlayerStrength(1200, null), new PlayerStrength(1200, null)), match);
    }

    [Fact]
    public void Replay_PredictionDoesNotDependOnTheResultOfTheMatch()
    {
        var first = CreateMatch(Rome, Alice, Bob);

        var aliceWins = PredictionBacktest.Replay([first, CreateMatch(Paris, Alice, Bob)], 2025).Single();
        var bobWins = PredictionBacktest.Replay([first, CreateMatch(Paris, Bob, Alice)], 2025).Single();

        // Same ratings for each player, whoever wins: only the sides change.
        Assert.Equal((aliceWins.Winner, aliceWins.Loser), (bobWins.Loser, bobWins.Winner));
        Assert.Equal(1265.6632, aliceWins.Winner.Overall, 4);
        Assert.Equal(1265.6632, aliceWins.Winner.Surface!.Value, 4);
    }

    [Fact]
    public void Replay_LaterMatches_DoNotChangeAnEarlierPrediction()
    {
        var first = CreateMatch(Rome, Alice, Bob);

        var alone = PredictionBacktest.Replay([first], 2024)[0];
        var followed = PredictionBacktest.Replay([CreateMatch(Paris, Bob, Alice), first], 2024)[0];

        Assert.Equal(alone, followed);
    }

    [Fact]
    public void Replay_ChallengersAndQualifying_ChangeTheRatingsButAreNotPredicted()
    {
        var challenger = CreateTournament("2024-900", 2024, Surface.Hard, TournamentLevel.Challenger);

        var match = Assert.Single(PredictionBacktest.Replay(
            [
                CreateMatch(challenger, Alice, Bob),
                CreateMatch(Rome, Alice, Bob, Round.QualifyingRound1),
                CreateMatch(Paris, Alice, Bob)
            ],
            2024));

        Assert.Equal(2025, match.Season);
        Assert.True(match.Winner.Overall > 1300);
    }

    [Fact]
    public void Score_ComputesBrierScoreAndAccuracy()
    {
        // Best of five and 200 points: the favourite has 75.97%. One wins, the other loses.
        PastMatch[] matches = [CreatePastMatch(2000, 1800), CreatePastMatch(1800, 2000)];

        var score = PredictionBacktest.Score(matches, Model);

        Assert.Equal(2, score.Matches);
        Assert.Equal((0.2403 * 0.2403 + 0.7597 * 0.7597) / 2, score.Brier, 3);
        Assert.Equal(0.5, score.Accuracy);
    }

    [Fact]
    public void Calibrate_GroupsMatchesByProbabilityOfTheFavourite()
    {
        PastMatch[] matches =
        [
            CreatePastMatch(2000, 1800), CreatePastMatch(2000, 1800), CreatePastMatch(2000, 1800), CreatePastMatch(1800, 2000),
            CreatePastMatch(3000, 1000)
        ];

        var groups = PredictionBacktest.Calibrate(matches, Model);

        Assert.Equal([4, 1], groups.Select(g => g.Matches));
        Assert.Equal(0.7597, groups[0].Predicted, 4);
        Assert.Equal(0.75, groups[0].Actual);
        Assert.Equal(1, groups[1].Actual);
    }

    private static PastMatch CreatePastMatch(double winner, double loser) =>
        new(2024, 5, new PlayerStrength(winner, null), new PlayerStrength(loser, null));

    private static Tournament CreateTournament(
        string id,
        int season,
        Surface surface,
        TournamentLevel level = TournamentLevel.Tour) => new()
    {
        Id = id,
        Name = id,
        Season = season,
        Level = level,
        StartDate = new DateOnly(season, 5, 7),
        Surface = surface
    };

    private static Match CreateMatch(Tournament tournament, int winnerId, int loserId, Round round = Round.Final) => new()
    {
        TournamentId = tournament.Id,
        Tournament = tournament,
        MatchNumber = 1,
        Round = round,
        WinnerId = winnerId,
        LoserId = loserId,
        BestOf = 3,
        Outcome = MatchOutcome.Completed
    };
}
