using System.Net;
using TennisElo.Api.EloRanking;
using TennisElo.Core.Elo;
using TennisElo.Core.Players;

namespace TennisElo.Api.IntegrationTests.EloRanking;

public class EloRankingEndpointsTests(PostgreSqlFixture database) : ApiTestBase(database)
{
    private static readonly DateOnly Latest = new(2026, 5, 25);

    [Fact]
    public async Task GetRanking_ReturnsPlayersFromHighestRating()
    {
        await SaveAsync(
            new Player { Id = 1, FirstName = "Alex", LastName = "Martin", CountryCode = "FRA" },
            CreateRating(1, 1812.3456, Latest, matchesPlayed: 40),
            new Player { Id = 2, LastName = "Lopez" },
            CreateRating(2, 2001.5, Latest.AddDays(-7), matchesPlayed: 90));

        var ranking = await GetAsync<EloRankingResponse>("/rankings/elo");

        Assert.Equal(Latest, ranking.LatestTournamentDate);
        Assert.Equal(
            [
                new RankedPlayerResponse(1, 2, null, "Lopez", null, 2001.5, 90, Latest.AddDays(-7)),
                new RankedPlayerResponse(2, 1, "Alex", "Martin", "FRA", 1812.3, 40, Latest)
            ],
            ranking.Items);
    }

    [Theory]
    [InlineData("", new[] { 2, 3 })]
    [InlineData("?includeInactive=false", new[] { 2, 3 })]
    [InlineData("?includeInactive=true", new[] { 1, 2, 3 })]
    public async Task GetRanking_InactivePlayers_AreHiddenByDefault(string query, int[] expectedIds)
    {
        await SaveAsync(
            new Player { Id = 1 }, CreateRating(1, 2300, Latest.AddDays(-365)),
            new Player { Id = 2 }, CreateRating(2, 2000, Latest.AddDays(-364)), // exactly 52 weeks: still active
            new Player { Id = 3 }, CreateRating(3, 1900, Latest));

        var ranking = await GetAsync<EloRankingResponse>($"/rankings/elo{query}");

        Assert.Equal(expectedIds, ranking.Items.Select(p => p.PlayerId));
        Assert.Equal(Enumerable.Range(1, expectedIds.Length), ranking.Items.Select(p => p.Rank));
        Assert.Equal(expectedIds.Length, ranking.TotalCount);
    }

    [Fact]
    public async Task GetRanking_Pages_ContinueRanksAndContainEachPlayerOnce()
    {
        // Same rating on purpose: only the id can make the order stable.
        await SaveAsync([.. Enumerable.Range(1, 5).SelectMany(id =>
            new object[] { new Player { Id = id }, CreateRating(id, 1500, Latest) })]);

        var pages = new List<EloRankingResponse>();
        for (var page = 1; page <= 3; page++)
        {
            pages.Add(await GetAsync<EloRankingResponse>($"/rankings/elo?page={page}&pageSize=2"));
        }

        Assert.Equal([1, 2, 3, 4, 5], pages.SelectMany(p => p.Items).Select(p => p.PlayerId));
        Assert.Equal([1, 2, 3, 4, 5], pages.SelectMany(p => p.Items).Select(p => p.Rank));
        Assert.All(pages, p => Assert.Equal(5, p.TotalCount));
    }

    [Fact]
    public async Task GetRanking_WithoutRatings_ReturnsEmptyPage()
    {
        var ranking = await GetAsync<EloRankingResponse>("/rankings/elo");

        Assert.Null(ranking.LatestTournamentDate);
        Assert.Empty(ranking.Items);
        Assert.Equal((1, 20, 0), (ranking.Page, ranking.PageSize, ranking.TotalCount));
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("pageSize=101")]
    [InlineData("includeInactive=maybe")]
    public Task GetRanking_InvalidParameter_ReturnsBadRequest(string query) =>
        AssertProblemAsync($"/rankings/elo?{query}", HttpStatusCode.BadRequest);

    private static PlayerRating CreateRating(int playerId, double rating, DateOnly lastTournament, int matchesPlayed = 10) => new()
    {
        PlayerId = playerId,
        Rating = rating,
        MatchesPlayed = matchesPlayed,
        LastTournamentDate = lastTournament
    };
}
