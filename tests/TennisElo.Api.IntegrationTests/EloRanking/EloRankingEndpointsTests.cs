using System.Net;
using TennisElo.Api.EloRanking;
using TennisElo.Core.Elo;
using TennisElo.Core.Players;
using TennisElo.Core.Tournaments;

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

        Assert.Null(ranking.Surface);
        Assert.Equal(Latest, ranking.LatestTournamentDate);
        Assert.Equal(
            [
                new RankedPlayerResponse(1, 2, null, "Lopez", null, 2001.5, 90, Latest.AddDays(-7), null),
                new RankedPlayerResponse(2, 1, "Alex", "Martin", "FRA", 1812.3, 40, Latest, null)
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
    public async Task GetRanking_BySurface_SortsByAverageOfOverallAndSurfaceRatings()
    {
        await SaveAsync(
            new Player { Id = 1 }, CreateRating(1, 2000, Latest, matchesPlayed: 90),
            CreateSurfaceRating(1, Surface.Clay, 1700), CreateSurfaceRating(1, Surface.Grass, 2400),
            new Player { Id = 2 }, CreateRating(2, 1900, Latest, matchesPlayed: 80),
            CreateSurfaceRating(2, Surface.Clay, 1850.5),
            // Best overall, but never played on clay.
            new Player { Id = 3 }, CreateRating(3, 2300, Latest), CreateSurfaceRating(3, Surface.Hard, 2300));

        var ranking = await GetAsync<EloRankingResponse>("/rankings/elo?surface=Clay");

        Assert.Equal(Surface.Clay, ranking.Surface);
        Assert.Equal(2, ranking.TotalCount);
        Assert.Equal(
            [
                new RankedPlayerResponse(1, 2, null, null, null, 1875.2, 80, Latest, new SurfaceDetailsResponse(1900, 1850.5, 5)),
                new RankedPlayerResponse(2, 1, null, null, null, 1850, 90, Latest, new SurfaceDetailsResponse(2000, 1700, 5))
            ],
            ranking.Items);
    }

    [Fact]
    public async Task GetRanking_BySurface_ActivityIsMeasuredOnAllSurfaces()
    {
        await SaveAsync(
            // Active, but not on grass for two years.
            new Player { Id = 1 }, CreateRating(1, 2000, Latest),
            CreateSurfaceRating(1, Surface.Grass, 1900, Latest.AddDays(-730)),
            new Player { Id = 2 }, CreateRating(2, 2200, Latest.AddDays(-365)),
            CreateSurfaceRating(2, Surface.Grass, 2200, Latest.AddDays(-365)));

        var active = await GetAsync<EloRankingResponse>("/rankings/elo?surface=Grass");
        var all = await GetAsync<EloRankingResponse>("/rankings/elo?surface=Grass&includeInactive=true");

        Assert.Equal([1], active.Items.Select(p => p.PlayerId));
        Assert.Equal([2, 1], all.Items.Select(p => p.PlayerId));
    }

    [Fact]
    public async Task GetRanking_EveryRatedSurface_IsAccepted()
    {
        foreach (var surface in EloRatingEngine.RatedSurfaces)
        {
            Assert.Equal(surface, (await GetAsync<EloRankingResponse>($"/rankings/elo?surface={surface}")).Surface);
        }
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
    [InlineData("surface=Carpet")] // no rating on carpet
    [InlineData("surface=Ice")]
    [InlineData("surface=9")]
    public Task GetRanking_InvalidParameter_ReturnsBadRequest(string query) =>
        AssertProblemAsync($"/rankings/elo?{query}", HttpStatusCode.BadRequest);

    private static PlayerRating CreateRating(int playerId, double rating, DateOnly lastTournament, int matchesPlayed = 10) => new()
    {
        PlayerId = playerId,
        Rating = rating,
        MatchesPlayed = matchesPlayed,
        LastTournamentDate = lastTournament
    };

    private static PlayerSurfaceRating CreateSurfaceRating(
        int playerId,
        Surface surface,
        double rating,
        DateOnly? lastTournament = null) => new()
    {
        PlayerId = playerId,
        Surface = surface,
        Rating = rating,
        MatchesPlayed = 5,
        LastTournamentDate = lastTournament ?? Latest
    };
}
