using System.Net;
using TennisElo.Api.Common;
using TennisElo.Api.Tournaments;
using TennisElo.Core.Tournaments;

namespace TennisElo.Api.IntegrationTests.Tournaments;

public class TournamentEndpointsTests(PostgreSqlFixture database) : ApiTestBase(database)
{
    [Fact]
    public async Task GetTournament_ExistingId_ReturnsTournament()
    {
        await SaveSampleAsync();

        var tournament = await GetAsync<TournamentResponse>("/tournaments/2019-M020");

        Assert.Equal(
            new TournamentResponse(
                "2019-M020", "Brisbane", 2019, Surface.Hard, TournamentLevel.Tour, new DateOnly(2018, 12, 31), 32),
            tournament);
    }

    [Fact]
    public Task GetTournament_MissingId_ReturnsNotFound() =>
        AssertProblemAsync("/tournaments/2019-M020", HttpStatusCode.NotFound);

    [Theory]
    [InlineData("", new[] { "2019-352", "2019-520", "2019-M020", "2018-520" })] // most recent first
    [InlineData("search=ROLAND", new[] { "2019-520", "2018-520" })]
    [InlineData("season=2019", new[] { "2019-352", "2019-520", "2019-M020" })]   // includes the one started in 2018
    [InlineData("season=2018", new[] { "2018-520" })]
    [InlineData("search=roland&season=2019", new[] { "2019-520" })]
    [InlineData("level=GrandSlam", new[] { "2019-520", "2018-520" })]
    [InlineData("level=GrandSlam&season=2019", new[] { "2019-520" })]
    [InlineData("level=DavisCup", new string[0])]
    [InlineData("search=%25", new string[0])]                                    // % is not a wildcard
    [InlineData("season=1900", new string[0])]
    public async Task GetTournaments_Filters_ReturnMatchingEditions(string query, string[] expectedIds)
    {
        await SaveSampleAsync();

        var result = await GetAsync<PagedResponse<TournamentResponse>>($"/tournaments?{query}");

        Assert.Equal(expectedIds, result.Items.Select(t => t.Id));
        Assert.Equal(expectedIds.Length, result.TotalCount);
    }

    [Fact]
    public async Task GetTournaments_Pages_ContainEachTournamentOnce()
    {
        // Same date and name on purpose: only the id can make the order stable.
        await SaveAsync([.. Enumerable.Range(1, 5).Select(n => CreateTournament($"2020-{n}", "Same", 2020, new DateOnly(2020, 1, 6)))]);

        var pages = new List<PagedResponse<TournamentResponse>>();
        for (var page = 1; page <= 3; page++)
        {
            pages.Add(await GetAsync<PagedResponse<TournamentResponse>>($"/tournaments?page={page}&pageSize=2"));
        }

        Assert.Equal(["2020-1", "2020-2", "2020-3", "2020-4", "2020-5"], pages.SelectMany(p => p.Items).Select(t => t.Id));
        Assert.All(pages, p => Assert.Equal(5, p.TotalCount));
    }

    [Theory]
    [InlineData(100, HttpStatusCode.OK)]
    [InlineData(101, HttpStatusCode.BadRequest)]
    public async Task GetTournaments_Search_HasAMaximumLength(int length, HttpStatusCode expectedStatus)
    {
        var response = await Client.GetAsync($"/tournaments?search={new string('a', length)}");

        Assert.Equal(expectedStatus, response.StatusCode);
    }

    [Theory]
    [InlineData("pageSize=101")]
    [InlineData("season=abc")]
    [InlineData("level=Unknown")]
    [InlineData("level=grandslam")] // case matters, as in the JSON
    [InlineData("level=99")]
    public Task GetTournaments_InvalidParameter_ReturnsBadRequest(string query) =>
        AssertProblemAsync($"/tournaments?{query}", HttpStatusCode.BadRequest);

    private Task SaveSampleAsync() => SaveAsync(
        CreateTournament("2018-520", "Roland Garros", 2018, new DateOnly(2018, 5, 28), TournamentLevel.GrandSlam),
        CreateTournament("2019-M020", "Brisbane", 2019, new DateOnly(2018, 12, 31)),
        CreateTournament("2019-520", "Roland Garros", 2019, new DateOnly(2019, 5, 27), TournamentLevel.GrandSlam),
        CreateTournament("2019-352", "Paris Masters", 2019, new DateOnly(2019, 10, 28), TournamentLevel.Masters));

    private static Tournament CreateTournament(
        string id, string name, int season, DateOnly startDate, TournamentLevel level = TournamentLevel.Tour) => new()
    {
        Id = id,
        Name = name,
        Season = season,
        Surface = Surface.Hard,
        Level = level,
        StartDate = startDate,
        DrawSize = 32
    };
}
