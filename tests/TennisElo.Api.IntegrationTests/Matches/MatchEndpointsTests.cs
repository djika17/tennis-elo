using System.Net;
using TennisElo.Api.Common;
using TennisElo.Api.Matches;
using TennisElo.Core.Matches;
using TennisElo.Core.Players;
using TennisElo.Core.Tournaments;

namespace TennisElo.Api.IntegrationTests.Matches;

public class MatchEndpointsTests(PostgreSqlFixture database) : ApiTestBase(database)
{
    [Fact]
    public async Task GetMatch_ExistingId_ReturnsMatchWithNames()
    {
        await SaveSampleAsync();
        var id = (await GetAsync<PagedResponse<MatchResponse>>("/matches")).Items[0].Id;

        var match = await GetAsync<MatchResponse>($"/matches/{id}");

        var expected = new MatchResponse(
            id,
            new MatchTournamentResponse("2021-1", "New Open", 2021, Surface.Clay, TournamentLevel.Tour, new DateOnly(2021, 1, 4)),
            Round.Final,
            new MatchPlayerResponse(1, "Alex", "Martin", 5),
            new MatchPlayerResponse(3, "Sam", "Lopez", null),
            "6-4 6-4",
            MatchOutcome.Completed,
            3,
            null);
        Assert.Equal(expected, match);
    }

    [Fact]
    public Task GetMatch_MissingId_ReturnsNotFound() => AssertProblemAsync("/matches/1", HttpStatusCode.NotFound);

    [Fact]
    public async Task GetMatches_ReturnsMostRecentFirst()
    {
        await SaveSampleAsync();

        var result = await GetAsync<PagedResponse<MatchResponse>>("/matches");

        Assert.Equal(
            [("2021-1", Round.Final), ("2020-1", Round.Final), ("2020-1", Round.SemiFinal)],
            result.Items.Select(m => (m.Tournament.Id, m.Round)));
    }

    [Theory]
    [InlineData(1, 2)] // one win and one loss
    [InlineData(2, 2)]
    [InlineData(99, 0)]
    public async Task GetMatches_PlayerId_ReturnsWinsAndLosses(int playerId, int expectedCount)
    {
        await SaveSampleAsync();

        var result = await GetAsync<PagedResponse<MatchResponse>>($"/matches?playerId={playerId}");

        Assert.Equal(expectedCount, result.TotalCount);
        Assert.All(result.Items, m => Assert.True(m.Winner.Id == playerId || m.Loser.Id == playerId));
    }

    [Theory]
    [InlineData("tournamentId=2020-1", 2)]
    [InlineData("tournamentId=2020", 0)]                  // exact id, not a part of it
    [InlineData("season=2020", 2)]
    [InlineData("season=2021", 1)]
    [InlineData("surface=Clay", 1)]
    [InlineData("surface=Hard", 0)]                       // the surface of "Old Open" is unknown
    [InlineData("playerId=1&season=2020", 1)]
    [InlineData("playerId=3&season=2021&surface=Clay&tournamentId=2021-1", 1)]
    [InlineData("playerId=2&surface=Clay", 0)]
    public async Task GetMatches_Filters_AreCombined(string query, int expectedCount)
    {
        await SaveSampleAsync();

        var result = await GetAsync<PagedResponse<MatchResponse>>($"/matches?{query}");

        Assert.Equal(expectedCount, result.TotalCount);
        Assert.Equal(expectedCount, result.Items.Count);
    }

    [Fact]
    public async Task GetMatches_Pages_ContainEachMatchOnce()
    {
        // Same date and match numbers on purpose: the tournament id must also be part of the order.
        var date = new DateOnly(2020, 1, 6);
        await SaveAsync(
            new Player { Id = 1 },
            new Player { Id = 2 },
            new Tournament { Id = "2020-1", Name = "Same", Season = 2020, Level = TournamentLevel.Tour, StartDate = date },
            new Tournament { Id = "2020-2", Name = "Same", Season = 2020, Level = TournamentLevel.Tour, StartDate = date },
            CreateMatch("2020-1", 1, Round.SemiFinal, winnerId: 1, loserId: 2),
            CreateMatch("2020-2", 1, Round.SemiFinal, winnerId: 1, loserId: 2),
            CreateMatch("2020-1", 2, Round.Final, winnerId: 1, loserId: 2),
            CreateMatch("2020-2", 2, Round.Final, winnerId: 1, loserId: 2));

        var pages = new List<PagedResponse<MatchResponse>>();
        for (var page = 1; page <= 2; page++)
        {
            pages.Add(await GetAsync<PagedResponse<MatchResponse>>($"/matches?page={page}&pageSize=3"));
        }

        Assert.Equal([3, 1], pages.Select(p => p.Items.Count));
        Assert.Equal(
            [("2020-1", Round.Final), ("2020-1", Round.SemiFinal), ("2020-2", Round.Final), ("2020-2", Round.SemiFinal)],
            pages.SelectMany(p => p.Items).Select(m => (m.Tournament.Id, m.Round)));
        Assert.All(pages, p => Assert.Equal(4, p.TotalCount));
    }

    [Theory]
    [InlineData(50, HttpStatusCode.OK)]
    [InlineData(51, HttpStatusCode.BadRequest)]
    public async Task GetMatches_TournamentId_HasAMaximumLength(int length, HttpStatusCode expectedStatus)
    {
        var response = await Client.GetAsync($"/matches?tournamentId={new string('a', length)}");

        Assert.Equal(expectedStatus, response.StatusCode);
    }

    [Theory]
    [InlineData("surface=Ice")]
    [InlineData("surface=99")]
    [InlineData("season=abc")]
    [InlineData("pageSize=101")]
    [InlineData("playerId=abc")]
    public Task GetMatches_InvalidParameter_ReturnsBadRequest(string query) =>
        AssertProblemAsync($"/matches?{query}", HttpStatusCode.BadRequest);

    private Task SaveSampleAsync() => SaveAsync(
        new Player { Id = 1, FirstName = "Alex", LastName = "Martin" },
        new Player { Id = 2, FirstName = "Adam", LastName = "Novak" },
        new Player { Id = 3, FirstName = "Sam", LastName = "Lopez" },
        new Tournament { Id = "2020-1", Name = "Old Open", Season = 2020, Level = TournamentLevel.Tour, StartDate = new DateOnly(2020, 1, 6) },
        new Tournament
        {
            Id = "2021-1", Name = "New Open", Season = 2021, Level = TournamentLevel.Tour, Surface = Surface.Clay, StartDate = new DateOnly(2021, 1, 4)
        },
        CreateMatch("2020-1", 299, Round.SemiFinal, winnerId: 2, loserId: 3),
        CreateMatch("2020-1", 300, Round.Final, winnerId: 2, loserId: 1),
        CreateMatch("2021-1", 300, Round.Final, winnerId: 1, loserId: 3, winnerRank: 5));

    private static Match CreateMatch(
        string tournamentId, int number, Round round, int winnerId, int loserId, int? winnerRank = null) => new()
    {
        TournamentId = tournamentId,
        MatchNumber = number,
        Round = round,
        WinnerId = winnerId,
        LoserId = loserId,
        WinnerRank = winnerRank,
        Score = "6-4 6-4",
        Outcome = MatchOutcome.Completed,
        WinnerSets = 2,
        LoserSets = 0,
        BestOf = 3
    };
}
