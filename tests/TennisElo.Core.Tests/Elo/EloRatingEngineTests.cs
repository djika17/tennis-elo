using TennisElo.Core.Elo;
using TennisElo.Core.Matches;
using TennisElo.Core.Tournaments;

namespace TennisElo.Core.Tests.Elo;

public class EloRatingEngineTests
{
    private const int Alice = 1;
    private const int Bob = 2;
    private const int Carol = 3;

    private static readonly Tournament Rome = CreateTournament("2025-416", new DateOnly(2025, 5, 7), Surface.Clay);
    private static readonly Tournament Halle = CreateTournament("2025-500", new DateOnly(2025, 6, 16), Surface.Grass);

    [Fact]
    public void Compute_NoMatch_ReturnsNothing()
    {
        var result = EloRatingEngine.Compute([]);

        Assert.Empty(result.Ratings);
        Assert.Empty(result.History);
    }

    [Fact]
    public void Compute_TwoNewPlayers_StartFromInitialRating()
    {
        var ratings = Compute(CreateMatch(Rome, 1, Round.Final, Alice, Bob));

        Assert.Equal(2, ratings.Count);
        Assert.Equal(1265.6632, ratings[Alice].Rating, 4);
        Assert.Equal(1134.3368, ratings[Bob].Rating, 4);
        Assert.All(ratings.Values, r => Assert.Equal(1, r.MatchesPlayed));
        Assert.All(ratings.Values, r => Assert.Equal(Rome.StartDate, r.LastTournamentDate));
    }

    [Theory]
    [InlineData(Surface.Clay)]
    [InlineData(Surface.Grass)]
    [InlineData(null)]
    public void Compute_SurfaceChange_KeepsOneOverallRating(Surface? secondSurface)
    {
        var second = CreateTournament("2025-600", new DateOnly(2025, 7, 1), secondSurface);

        var ratings = Compute(
            CreateMatch(Rome, 1, Round.Final, Alice, Bob),
            CreateMatch(second, 1, Round.Final, Alice, Carol));

        // Carol loses less than against a new player, because the win on clay already raised Alice's rating.
        Assert.Equal(1146.6011, ratings[Carol].Rating, 3);
        Assert.Equal(2, ratings[Alice].MatchesPlayed);
        Assert.Equal(second.StartDate, ratings[Alice].LastTournamentDate);
    }

    [Theory]
    [InlineData(MatchOutcome.Walkover, null, null)]
    [InlineData(MatchOutcome.Abandoned, 1, 0)]
    [InlineData(MatchOutcome.Retired, 0, 0)]
    public void Compute_MatchThatDoesNotCount_IsIgnored(MatchOutcome outcome, int? winnerSets, int? loserSets)
    {
        var ratings = Compute(
            CreateMatch(Rome, 1, Round.Final, Alice, Bob),
            CreateMatch(Halle, 1, Round.SemiFinal, Bob, Alice, outcome, winnerSets, loserSets),
            CreateMatch(Halle, 2, Round.SemiFinal, Carol, Bob, outcome, winnerSets, loserSets));

        Assert.Equal(1265.6632, ratings[Alice].Rating, 4);
        Assert.Equal(1, ratings[Alice].MatchesPlayed);
        Assert.Equal(Rome.StartDate, ratings[Alice].LastTournamentDate);
        Assert.False(ratings.ContainsKey(Carol));
    }

    [Fact]
    public void Compute_RetirementAfterOneSet_CountsLikeACompletedMatch()
    {
        var retired = Compute(CreateMatch(Rome, 1, Round.Final, Alice, Bob, MatchOutcome.Retired, 1, 0));
        var completed = Compute(CreateMatch(Rome, 1, Round.Final, Alice, Bob));

        Assert.Equal(completed, retired);
    }

    [Fact]
    public void Compute_MatchNumbersContradictRounds_FollowsRounds()
    {
        var ratings = Compute(
            CreateMatch(Rome, 1, Round.Final, Alice, Carol),
            CreateMatch(Rome, 2, Round.SemiFinal, Alice, Bob));

        // Alice met Carol after beating Bob. In the other order, Carol would be at 1134.
        Assert.Equal(1134.3368, ratings[Bob].Rating, 4);
        Assert.Equal(1146.6011, ratings[Carol].Rating, 3);
    }

    [Fact]
    public void Compute_QualifyingRounds_ComeBeforeTheMainDraw()
    {
        var ratings = Compute(
            CreateMatch(Rome, 1, Round.RoundOf128, Alice, Carol),
            CreateMatch(Rome, 2, Round.QualifyingRound3, Alice, Bob));

        // Same ratings as above: Alice qualified before meeting Carol.
        Assert.Equal(1134.3368, ratings[Bob].Rating, 4);
        Assert.Equal(1146.6011, ratings[Carol].Rating, 3);
    }

    [Fact]
    public void Compute_SameMatchesInAnotherOrder_ReturnsSameRatings()
    {
        // Two tournaments start on the same day: their order must not depend on the input.
        var stuttgart = CreateTournament("2025-321", Halle.StartDate, Surface.Grass);
        Match[] matches =
        [
            CreateMatch(Rome, 1, Round.RoundRobin, Alice, Bob),
            CreateMatch(Rome, 2, Round.RoundRobin, Bob, Carol),
            CreateMatch(Halle, 1, Round.Final, Carol, Alice),
            CreateMatch(stuttgart, 1, Round.Final, Bob, Alice)
        ];

        Assert.Equal(Compute(matches), Compute([.. matches.Reverse()]));
    }

    [Fact]
    public void ComputeForSurface_IgnoresOtherSurfaces()
    {
        var carpet = CreateTournament("2025-700", new DateOnly(2025, 7, 1), Surface.Carpet);
        var unknown = CreateTournament("2025-800", new DateOnly(2025, 8, 1), null);
        Match[] matches =
        [
            CreateMatch(Rome, 1, Round.Final, Alice, Bob),
            CreateMatch(Halle, 1, Round.Final, Bob, Alice),
            CreateMatch(carpet, 1, Round.Final, Carol, Alice),
            CreateMatch(unknown, 1, Round.Final, Carol, Bob)
        ];

        var clay = EloRatingEngine.ComputeForSurface(matches, Surface.Clay).Ratings.ToDictionary(r => r.PlayerId);
        var grass = EloRatingEngine.ComputeForSurface(matches, Surface.Grass).Ratings.ToDictionary(r => r.PlayerId);

        // Each surface starts again from 1200: one win on clay, one loss on grass.
        Assert.Equal(new EloRating(Alice, clay[Alice].Rating, 1, Rome.StartDate, null), clay[Alice]);
        Assert.Equal(1265.6632, clay[Alice].Rating, 4);
        Assert.Equal(1134.3368, grass[Alice].Rating, 4);
        Assert.False(clay.ContainsKey(Carol));
        Assert.False(grass.ContainsKey(Carol));
    }

    [Fact]
    public void ComputeForSurface_PlayerWithoutMatchOnSurface_HasNoRating()
    {
        Assert.Empty(EloRatingEngine.ComputeForSurface([CreateMatch(Rome, 1, Round.Final, Alice, Bob)], Surface.Hard).Ratings);
    }

    [Fact]
    public void RatedSurfaces_LeaveOutCarpet()
    {
        Assert.Equal([Surface.Hard, Surface.Clay, Surface.Grass], EloRatingEngine.RatedSurfaces);
    }

    [Fact]
    public void Compute_First20Matches_HaveNoPeak()
    {
        var ratings = Compute(CreateWins(Rome, 20, Alice, Bob));

        Assert.Equal(20, ratings[Alice].MatchesPlayed);
        Assert.Null(ratings[Alice].Peak);
    }

    [Fact]
    public void Compute_21stMatch_SetsThePeakEvenBelowAnEarlierRating()
    {
        // Alice was higher after 20 wins, but only the rating after her first loss counts.
        var ratings = Compute(
        [
            .. CreateWins(Rome, 20, Alice, Bob),
            CreateMatch(Halle, 1, Round.Final, Bob, Alice)
        ]);

        Assert.Equal(new EloPeak(ratings[Alice].Rating, Halle.StartDate), ratings[Alice].Peak);
    }

    [Fact]
    public void Compute_LossesAfterThePeak_KeepThePeak()
    {
        var wins = CreateWins(Rome, 25, Alice, Bob);
        var atPeak = Compute(wins)[Alice];

        var later = Compute([.. wins, CreateMatch(Halle, 1, Round.Final, Bob, Alice)])[Alice];

        Assert.True(later.Rating < atPeak.Rating);
        Assert.Equal(new EloPeak(atPeak.Rating, Rome.StartDate), later.Peak);
    }

    [Fact]
    public void Compute_Walkover_DoesNotCountTowardsThePeak()
    {
        var ratings = Compute(
        [
            .. CreateWins(Rome, 20, Alice, Bob),
            CreateMatch(Halle, 1, Round.Final, Alice, Bob, MatchOutcome.Walkover)
        ]);

        Assert.Null(ratings[Alice].Peak);
    }

    [Fact]
    public void ComputeForSurface_PeakOnlyUsesMatchesOnTheSurface()
    {
        Match[] matches = [.. CreateWins(Rome, 21, Alice, Bob), .. CreateWins(Halle, 20, Alice, Bob)];

        var clay = EloRatingEngine.ComputeForSurface(matches, Surface.Clay).Ratings.Single(r => r.PlayerId == Alice);
        var grass = EloRatingEngine.ComputeForSurface(matches, Surface.Grass).Ratings.Single(r => r.PlayerId == Alice);

        Assert.Equal(new EloPeak(clay.Rating, Rome.StartDate), clay.Peak);
        Assert.Null(grass.Peak);
        Assert.Equal(Halle.StartDate, Compute(matches)[Alice].Peak!.TournamentDate);
    }

    [Fact]
    public void Compute_History_KeepsTheRatingAtTheEndOfEachTournament()
    {
        Match[] rome =
        [
            CreateMatch(Rome, 1, Round.SemiFinal, Alice, Bob),
            CreateMatch(Rome, 2, Round.Final, Carol, Alice)
        ];
        var afterRome = Compute(rome);

        var result = EloRatingEngine.Compute([.. rome, CreateMatch(Halle, 1, Round.Final, Alice, Bob)]);

        // Two matches in Rome for Alice, but one point: the rating after the final she lost.
        Assert.Equal(
            [(Alice, Rome.Id), (Alice, Halle.Id), (Bob, Rome.Id), (Bob, Halle.Id), (Carol, Rome.Id)],
            result.History.Keys.OrderBy(k => k.PlayerId).ThenBy(k => k.TournamentId, StringComparer.Ordinal));
        Assert.Equal(afterRome[Alice], result.History[(Alice, Rome.Id)]);
        Assert.Equal(2, result.History[(Alice, Rome.Id)].MatchesPlayed);
        Assert.Equal(result.Ratings.Single(r => r.PlayerId == Alice), result.History[(Alice, Halle.Id)]);
    }

    [Fact]
    public void Compute_TournamentWithoutCountedMatch_IsNotInTheHistory()
    {
        var result = EloRatingEngine.Compute(
        [
            CreateMatch(Rome, 1, Round.Final, Alice, Bob),
            CreateMatch(Halle, 1, Round.Final, Alice, Bob, MatchOutcome.Walkover)
        ]);

        Assert.All(result.History.Keys, k => Assert.Equal(Rome.Id, k.TournamentId));
    }

    [Fact]
    public void Compute_TournamentNotLoaded_Throws()
    {
        var match = new Match
        {
            TournamentId = "2025-416",
            MatchNumber = 1,
            Round = Round.Final,
            WinnerId = Alice,
            LoserId = Bob,
            BestOf = 3,
            Outcome = MatchOutcome.Completed
        };

        Assert.Throws<ArgumentException>(() => EloRatingEngine.Compute([match]));
    }

    private static Dictionary<int, EloRating> Compute(params Match[] matches) =>
        EloRatingEngine.Compute(matches).Ratings.OrderBy(r => r.PlayerId).ToDictionary(r => r.PlayerId);

    private static Match[] CreateWins(Tournament tournament, int count, int winnerId, int loserId) =>
        [.. Enumerable.Range(1, count).Select(number => CreateMatch(tournament, number, Round.RoundRobin, winnerId, loserId))];

    private static Tournament CreateTournament(string id, DateOnly startDate, Surface? surface) => new()
    {
        Id = id,
        Name = id,
        Season = startDate.Year,
        Level = TournamentLevel.Tour,
        StartDate = startDate,
        Surface = surface
    };

    private static Match CreateMatch(
        Tournament tournament,
        int number,
        Round round,
        int winnerId,
        int loserId,
        MatchOutcome outcome = MatchOutcome.Completed,
        int? winnerSets = 2,
        int? loserSets = 0) => new()
    {
        TournamentId = tournament.Id,
        Tournament = tournament,
        MatchNumber = number,
        Round = round,
        WinnerId = winnerId,
        LoserId = loserId,
        BestOf = 3,
        Outcome = outcome,
        WinnerSets = winnerSets,
        LoserSets = loserSets
    };
}
