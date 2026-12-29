using System.Net;
using TennisElo.Api.WinProbability;
using TennisElo.Core.Elo;
using TennisElo.Core.Players;
using TennisElo.Core.Tournaments;

namespace TennisElo.Api.IntegrationTests.WinProbability;

public class WinProbabilityEndpointsTests(PostgreSqlFixture database) : ApiTestBase(database)
{
    private static readonly DateOnly Latest = new(2026, 5, 25);

    [Theory]
    [InlineData("", 3, false, 0.715)]
    [InlineData("?bestOf=5", 5, false, 0.76)]
    [InlineData("?surface=Clay&bestOf=5", 5, true, 0.5)] // same average on clay
    [InlineData("?surface=Hard&bestOf=5", 5, false, 0.76)] // the opponent has no rating on hard courts
    public async Task GetWinProbability_UsesSurfaceAndFormat(string query, int bestOf, bool usesSurface, double expected)
    {
        await SaveSampleAsync();

        var result = await GetAsync<WinProbabilityResponse>($"/players/1/win-probability/2{query}");

        Assert.Equal((bestOf, usesSurface), (result.BestOf, result.UsesSurfaceRatings));
        Assert.Equal((expected, Math.Round(1 - expected, 3)), (result.Player.WinProbability, result.Opponent.WinProbability));
    }

    [Fact]
    public async Task GetWinProbability_ReturnsTheRatingsUsedAndTheActivity()
    {
        await SaveSampleAsync();

        var result = await GetAsync<WinProbabilityResponse>("/players/2/win-probability/1?surface=Clay");

        Assert.Equal(Surface.Clay, result.Surface);
        Assert.Equal(new WinProbabilityPlayerResponse(2, null, "Lopez", 0.5, 1800, 2000, Latest, true), result.Player);
        // One day more than 52 weeks before the latest tournament: a probability, but not active.
        Assert.Equal(
            new WinProbabilityPlayerResponse(1, "Alex", "Martin", 0.5, 2000, 1800, Latest.AddDays(-365), false),
            result.Opponent);
    }

    [Fact]
    public async Task GetWinProbability_PlayerWithoutRating_HasNoProbability()
    {
        await SaveSampleAsync();
        await SaveAsync(new Player { Id = 3 });

        var result = await GetAsync<WinProbabilityResponse>("/players/1/win-probability/3?surface=Clay");

        Assert.Null(result.Player.WinProbability);
        Assert.Equal(new WinProbabilityPlayerResponse(3, null, null, null, null, null, null, false), result.Opponent);
        Assert.False(result.UsesSurfaceRatings);
    }

    [Theory]
    [InlineData("/players/1/win-probability/999", HttpStatusCode.NotFound)]
    [InlineData("/players/999/win-probability/1", HttpStatusCode.NotFound)]
    [InlineData("/players/1/win-probability/1", HttpStatusCode.BadRequest)]
    [InlineData("/players/1/win-probability/2?surface=Carpet", HttpStatusCode.BadRequest)]
    [InlineData("/players/1/win-probability/2?bestOf=4", HttpStatusCode.BadRequest)]
    public async Task GetWinProbability_InvalidRequest_ReturnsProblem(string url, HttpStatusCode expectedStatus)
    {
        await SaveSampleAsync();

        await AssertProblemAsync(url, expectedStatus);
    }

    private Task SaveSampleAsync() => SaveAsync(
        new Player { Id = 1, FirstName = "Alex", LastName = "Martin" },
        CreateRating(1, 2000, Latest.AddDays(-365)),
        CreateSurfaceRating(1, Surface.Clay, 1800),
        CreateSurfaceRating(1, Surface.Hard, 2200),
        new Player { Id = 2, LastName = "Lopez" },
        CreateRating(2, 1800, Latest),
        CreateSurfaceRating(2, Surface.Clay, 2000));

    private static PlayerRating CreateRating(int playerId, double rating, DateOnly lastTournamentDate) => new()
    {
        PlayerId = playerId,
        Rating = rating,
        MatchesPlayed = 50,
        LastTournamentDate = lastTournamentDate
    };

    private static PlayerSurfaceRating CreateSurfaceRating(int playerId, Surface surface, double rating) => new()
    {
        PlayerId = playerId,
        Surface = surface,
        Rating = rating,
        MatchesPlayed = 20,
        LastTournamentDate = Latest
    };
}
