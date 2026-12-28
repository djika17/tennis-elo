using System.Net;
using TennisElo.Api.Common;
using TennisElo.Api.Players;
using TennisElo.Core.Players;

namespace TennisElo.Api.IntegrationTests.Players;

public class PlayerEndpointsTests(PostgreSqlFixture database) : ApiTestBase(database)
{
    [Fact]
    public async Task GetPlayer_ExistingId_ReturnsPlayer()
    {
        await SaveAsync(new Player
        {
            Id = 1, FirstName = "Alex", LastName = "Martin", Hand = Hand.Left, BirthDate = new DateOnly(1990, 1, 15), CountryCode = "FRA"
        });

        var player = await GetAsync<PlayerResponse>("/players/1");

        Assert.Equal(new PlayerResponse(1, "Alex", "Martin", Hand.Left, new DateOnly(1990, 1, 15), "FRA", null), player);
    }

    [Fact]
    public async Task GetPlayer_WritesEnumsAsText()
    {
        await SaveAsync(new Player { Id = 1, Hand = Hand.Left });

        Assert.Contains("\"hand\":\"Left\"", await Client.GetStringAsync("/players/1"));
    }

    [Fact]
    public Task GetPlayer_MissingId_ReturnsNotFound() => AssertProblemAsync("/players/1", HttpStatusCode.NotFound);

    [Theory]
    [InlineData("martin", new[] { 2, 1 })]        // any case, sorted by first name
    [InlineData("alex%20mar", new[] { 1 })]        // first name then last name
    [InlineData("%20%20martin%20", new[] { 2, 1 })] // spaces around the text are ignored
    [InlineData("%25", new[] { 3 })]               // % is searched as text, not as a wildcard
    [InlineData("nobody", new int[0])]
    public async Task GetPlayers_Search_FiltersByName(string search, int[] expectedIds)
    {
        await SaveAsync(
            new Player { Id = 1, FirstName = "Alex", LastName = "Martin" },
            new Player { Id = 2, FirstName = "Adam", LastName = "Martin" },
            new Player { Id = 3, FirstName = null, LastName = "100%" });

        var result = await GetAsync<PagedResponse<PlayerResponse>>($"/players?search={search}");

        Assert.Equal(expectedIds, result.Items.Select(p => p.Id));
        Assert.Equal(expectedIds.Length, result.TotalCount);
    }

    [Fact]
    public async Task GetPlayers_Pages_ContainEachPlayerOnce()
    {
        // Same name on purpose: only the id can make the order stable.
        await SaveAsync([.. Enumerable.Range(1, 5).Select(id => new Player { Id = id, LastName = "Same" })]);

        var pages = new List<PagedResponse<PlayerResponse>>();
        for (var page = 1; page <= 4; page++)
        {
            pages.Add(await GetAsync<PagedResponse<PlayerResponse>>($"/players?page={page}&pageSize=2"));
        }

        Assert.Equal([2, 2, 1, 0], pages.Select(p => p.Items.Count));
        Assert.Equal([1, 2, 3, 4, 5], pages.SelectMany(p => p.Items).Select(p => p.Id));
        Assert.All(pages, p => Assert.Equal(5, p.TotalCount));
    }

    [Fact]
    public async Task GetPlayers_WithoutParameters_UsesDefaultPaging()
    {
        var result = await GetAsync<PagedResponse<PlayerResponse>>("/players");

        Assert.Equal((1, 20, 0), (result.Page, result.PageSize, result.TotalCount));
    }

    [Theory]
    [InlineData(100, HttpStatusCode.OK)]
    [InlineData(101, HttpStatusCode.BadRequest)]
    public async Task GetPlayers_Search_HasAMaximumLength(int length, HttpStatusCode expectedStatus)
    {
        var response = await Client.GetAsync($"/players?search={new string('a', length)}");

        Assert.Equal(expectedStatus, response.StatusCode);
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("page=1000001")]
    [InlineData("pageSize=0")]
    [InlineData("pageSize=101")]
    [InlineData("page=abc")]
    public Task GetPlayers_InvalidPaging_ReturnsBadRequest(string query) =>
        AssertProblemAsync($"/players?{query}", HttpStatusCode.BadRequest);
}
