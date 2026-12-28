using System.Net;
using TennisElo.Api.Common;
using TennisElo.Api.HeadToHead;
using TennisElo.Api.Matches;
using TennisElo.Core.Matches;
using TennisElo.Core.Players;
using TennisElo.Core.Tournaments;

namespace TennisElo.Api.IntegrationTests.HeadToHead;

public class HeadToHeadEndpointsTests(PostgreSqlFixture database) : ApiTestBase(database)
{
    private int _matchNumber;

    [Fact]
    public async Task GetHeadToHead_CountsWinsInTotalAndBySurface()
    {
        await SaveSampleAsync();

        var result = await GetAsync<HeadToHeadResponse>("/players/1/head-to-head/2");

        Assert.Equal(new HeadToHeadPlayerResponse(1, "Alex", "Martin", 3), result.Player);
        Assert.Equal(new HeadToHeadPlayerResponse(2, "Adam", "Novak", 2), result.Opponent);
        Assert.Equal(
            [
                new HeadToHeadSurfaceResponse(Surface.Hard, 1, 1),
                new HeadToHeadSurfaceResponse(Surface.Clay, 2, 0),
                new HeadToHeadSurfaceResponse(null, 0, 1)
            ],
            result.Surfaces);
    }

    [Fact]
    public async Task GetHeadToHead_ReversedPlayers_ReversesTheResult()
    {
        await SaveSampleAsync();

        var result = await GetAsync<HeadToHeadResponse>("/players/2/head-to-head/1");

        Assert.Equal((2, 2), (result.Player.Id, result.Player.Wins));
        Assert.Equal((1, 3), (result.Opponent.Id, result.Opponent.Wins));
        Assert.Equal(new HeadToHeadSurfaceResponse(Surface.Clay, 0, 2), result.Surfaces[1]);
    }

    [Theory]
    [InlineData("", 3, 2)]
    [InlineData("?includeChallengers=true", 4, 4)]
    public async Task GetHeadToHead_ChallengersAndQualifying_AreCountedOnRequest(string query, int wins, int opponentWins)
    {
        await SaveSampleAsync();
        await SaveAsync(
            CreateTournament("2020-9", Surface.Clay, TournamentLevel.Challenger),
            CreateMatch("2020-9", winnerId: 1, loserId: 2),
            CreateMatch("2020-1", winnerId: 2, loserId: 1, round: Round.QualifyingRound1),
            CreateMatch("2020-1", winnerId: 2, loserId: 1, round: Round.QualifyingRound3));

        var result = await GetAsync<HeadToHeadResponse>($"/players/1/head-to-head/2{query}");

        Assert.Equal((wins, opponentWins), (result.Player.Wins, result.Opponent.Wins));
    }

    [Fact]
    public async Task GetHeadToHead_PlayersWhoNeverMet_ReturnsZero()
    {
        await SaveSampleAsync();

        var result = await GetAsync<HeadToHeadResponse>("/players/2/head-to-head/3");

        Assert.Equal((0, 0), (result.Player.Wins, result.Opponent.Wins));
        Assert.Empty(result.Surfaces);
    }

    [Theory]
    [InlineData("/players/1/head-to-head/99", HttpStatusCode.NotFound)]
    [InlineData("/players/99/head-to-head/1", HttpStatusCode.NotFound)]
    [InlineData("/players/1/head-to-head/1", HttpStatusCode.BadRequest)]
    [InlineData("/matches?opponentId=2", HttpStatusCode.BadRequest)]
    [InlineData("/matches?playerId=1&opponentId=1", HttpStatusCode.BadRequest)]
    [InlineData("/players/1/head-to-head/2?includeChallengers=maybe", HttpStatusCode.BadRequest)]
    public async Task InvalidRequest_ReturnsProblem(string url, HttpStatusCode expectedStatus)
    {
        await SaveSampleAsync();

        await AssertProblemAsync(url, expectedStatus);
    }

    [Theory]
    [InlineData("playerId=1&opponentId=2")]
    [InlineData("playerId=2&opponentId=1")]
    public async Task GetMatches_Opponent_ReturnsEveryMatchIncludingThoseNotCounted(string query)
    {
        await SaveSampleAsync();

        var result = await GetAsync<PagedResponse<MatchResponse>>($"/matches?{query}");

        Assert.Equal(7, result.TotalCount);
        Assert.Contains(result.Items, m => m.Outcome == MatchOutcome.Walkover);
        Assert.Contains(result.Items, m => m.Outcome == MatchOutcome.Abandoned);
        Assert.DoesNotContain(result.Items, m => m.Winner.Id == 3 || m.Loser.Id == 3);
    }

    private Task SaveSampleAsync() => SaveAsync(
        new Player { Id = 1, FirstName = "Alex", LastName = "Martin" },
        new Player { Id = 2, FirstName = "Adam", LastName = "Novak" },
        new Player { Id = 3, FirstName = "Sam", LastName = "Lopez" },
        CreateTournament("2020-1", Surface.Hard),
        CreateTournament("2020-2", Surface.Clay),
        CreateTournament("2020-3", null),
        CreateMatch("2020-1", winnerId: 1, loserId: 2),
        CreateMatch("2020-1", winnerId: 2, loserId: 1, MatchOutcome.Defaulted),
        CreateMatch("2020-2", winnerId: 1, loserId: 2),
        CreateMatch("2020-2", winnerId: 1, loserId: 2, MatchOutcome.Retired), // counts even without a finished set
        CreateMatch("2020-3", winnerId: 2, loserId: 1),
        // Listed, but not counted.
        CreateMatch("2020-1", winnerId: 1, loserId: 2, MatchOutcome.Walkover),
        CreateMatch("2020-2", winnerId: 2, loserId: 1, MatchOutcome.Abandoned),
        // Another opponent.
        CreateMatch("2020-1", winnerId: 1, loserId: 3));

    private static Tournament CreateTournament(
        string id, Surface? surface, TournamentLevel level = TournamentLevel.Tour) => new()
    {
        Id = id,
        Name = id,
        Season = 2020,
        Surface = surface,
        Level = level,
        StartDate = new DateOnly(2020, 1, 6)
    };

    private Match CreateMatch(
        string tournamentId, int winnerId, int loserId, MatchOutcome outcome = MatchOutcome.Completed, Round round = Round.RoundRobin) => new()
    {
        TournamentId = tournamentId,
        MatchNumber = ++_matchNumber,
        Round = round,
        WinnerId = winnerId,
        LoserId = loserId,
        Outcome = outcome,
        BestOf = 3
    };
}
