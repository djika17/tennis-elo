using System.Net;
using TennisElo.Api.PlayerStats;
using TennisElo.Core.Matches;
using TennisElo.Core.Players;
using TennisElo.Core.Statistics;
using TennisElo.Core.Tournaments;

namespace TennisElo.Api.IntegrationTests.PlayerStats;

public class PlayerStatsEndpointsTests(PostgreSqlFixture database) : ApiTestBase(database)
{
    private int _matchNumber;

    [Fact]
    public async Task GetStats_ReturnsTotalAndSurfaces()
    {
        await SaveSampleAsync();

        var stats = await GetAsync<PlayerStatsResponse>("/players/1/stats");

        Assert.Equal((1, "Alex", "Martin"), (stats.PlayerId, stats.FirstName, stats.LastName));
        Assert.Equal(new WinLossRecord(3, 2), stats.Total);
        Assert.Equal(
            [
                new SurfaceStatsResponse(Surface.Hard, new WinLossRecord(2, 1)),
                new SurfaceStatsResponse(Surface.Clay, new WinLossRecord(1, 0)),
                new SurfaceStatsResponse(null, new WinLossRecord(0, 1))
            ],
            stats.Surfaces);
    }

    [Fact]
    public async Task GetStats_ReturnsSeasonsFromTheMostRecent()
    {
        await SaveSampleAsync();

        var stats = await GetAsync<PlayerStatsResponse>("/players/1/stats");

        Assert.Equal([2020, 2019], stats.Seasons.Select(s => s.Season));

        var season2020 = stats.Seasons[0];
        Assert.Equal(new WinLossRecord(1, 1), season2020.Record);
        Assert.Equal(
            [
                new SurfaceStatsResponse(Surface.Clay, new WinLossRecord(1, 0)),
                new SurfaceStatsResponse(null, new WinLossRecord(0, 1))
            ],
            season2020.Surfaces);

        // Includes the tournament that started in December 2018.
        Assert.Equal(new WinLossRecord(2, 1), stats.Seasons[1].Record);
    }

    [Theory]
    [InlineData("", 3, 2)]
    [InlineData("?includeChallengers=true", 5, 3)]
    public async Task GetStats_ChallengersAndQualifying_AreCountedOnRequest(string query, int wins, int losses)
    {
        await SaveSampleAsync();
        await SaveAsync(
            CreateTournament("2020-9", 2020, Surface.Clay, new DateOnly(2020, 7, 6), TournamentLevel.Challenger),
            CreateMatch("2020-9", winnerId: 1, loserId: 2),
            CreateMatch("2020-1", winnerId: 1, loserId: 2, round: Round.QualifyingRound1),
            CreateMatch("2020-1", winnerId: 2, loserId: 1, round: Round.QualifyingRound2));

        var stats = await GetAsync<PlayerStatsResponse>($"/players/1/stats{query}");

        Assert.Equal(new WinLossRecord(wins, losses), stats.Total);
    }

    [Fact]
    public async Task GetStats_WritesWinRate()
    {
        await SaveSampleAsync();

        Assert.Contains("\"total\":{\"wins\":3,\"losses\":2,\"winRate\":0.6}", await Client.GetStringAsync("/players/1/stats"));
    }

    [Fact]
    public async Task GetStats_PlayerWithoutCountedMatch_ReturnsEmptyRecord()
    {
        await SaveSampleAsync();

        var stats = await GetAsync<PlayerStatsResponse>("/players/3/stats");

        Assert.Equal(new WinLossRecord(0, 0), stats.Total);
        Assert.Empty(stats.Surfaces);
        Assert.Empty(stats.Seasons);
    }

    [Fact]
    public Task GetStats_MissingPlayer_ReturnsNotFound() =>
        AssertProblemAsync("/players/1/stats", HttpStatusCode.NotFound);

    [Fact]
    public Task GetStats_InvalidParameter_ReturnsBadRequest() =>
        AssertProblemAsync("/players/1/stats?includeChallengers=maybe", HttpStatusCode.BadRequest);

    private Task SaveSampleAsync() => SaveAsync(
        new Player { Id = 1, FirstName = "Alex", LastName = "Martin" },
        new Player { Id = 2, FirstName = "Adam", LastName = "Novak" },
        new Player { Id = 3, FirstName = "Sam", LastName = "Lopez" },
        CreateTournament("2019-1", 2019, Surface.Hard, new DateOnly(2018, 12, 31)),
        CreateTournament("2019-2", 2019, Surface.Hard, new DateOnly(2019, 3, 4)),
        CreateTournament("2020-1", 2020, Surface.Clay, new DateOnly(2020, 5, 4)),
        CreateTournament("2020-2", 2020, null, new DateOnly(2020, 6, 1)),
        CreateMatch("2019-1", winnerId: 1, loserId: 2),
        CreateMatch("2019-1", winnerId: 1, loserId: 2, MatchOutcome.Retired),
        CreateMatch("2019-2", winnerId: 2, loserId: 1),
        CreateMatch("2020-1", winnerId: 1, loserId: 2),
        CreateMatch("2020-2", winnerId: 2, loserId: 1),
        // Not counted. They are the only matches of player 3.
        CreateMatch("2020-1", winnerId: 1, loserId: 3, MatchOutcome.Walkover),
        CreateMatch("2020-1", winnerId: 3, loserId: 1, MatchOutcome.Abandoned));

    private static Tournament CreateTournament(
        string id, int season, Surface? surface, DateOnly startDate, TournamentLevel level = TournamentLevel.Tour) => new()
    {
        Id = id,
        Name = id,
        Season = season,
        Surface = surface,
        Level = level,
        StartDate = startDate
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
