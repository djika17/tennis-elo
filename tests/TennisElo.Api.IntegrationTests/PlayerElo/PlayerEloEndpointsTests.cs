using System.Net;
using TennisElo.Api.PlayerElo;
using TennisElo.Core.Elo;
using TennisElo.Core.Players;
using TennisElo.Core.Tournaments;

namespace TennisElo.Api.IntegrationTests.PlayerElo;

public class PlayerEloEndpointsTests(PostgreSqlFixture database) : ApiTestBase(database)
{
    private static readonly DateOnly Last = new(2026, 5, 25);
    private static readonly DateOnly OverallPeak = new(2024, 1, 15);
    private static readonly DateOnly ClayPeak = new(2023, 5, 8);

    [Fact]
    public async Task GetElo_ReturnsRatingsAndPeaksOfThePlayerOnly()
    {
        await SaveAsync(
            new Player { Id = 1, FirstName = "Alex", LastName = "Martin" },
            CreateRating(1, 1812.3456, 1950.06, OverallPeak),
            CreateSurfaceRating(1, Surface.Grass, 1300, null, null),
            CreateSurfaceRating(1, Surface.Clay, 1700, 1755.56, ClayPeak),
            CreateSurfaceRating(1, Surface.Hard, 1600, 1600, Last),
            new Player { Id = 2 },
            CreateRating(2, 2000, 2100, OverallPeak),
            CreateSurfaceRating(2, Surface.Clay, 2000, 2100, ClayPeak));

        var elo = await GetAsync<PlayerEloResponse>("/players/1/elo");

        Assert.Equal((1, "Alex", "Martin"), (elo.PlayerId, elo.FirstName, elo.LastName));
        Assert.Equal(new EloResponse(1812.3, 50, Last, new EloPeakResponse(1950.1, OverallPeak)), elo.Overall);
        // Too few matches on grass: a rating, but no peak.
        Assert.Equal(
            [
                new SurfaceEloResponse(Surface.Hard, new EloResponse(1600, 25, Last, new EloPeakResponse(1600, Last))),
                new SurfaceEloResponse(Surface.Clay, new EloResponse(1700, 25, Last, new EloPeakResponse(1755.6, ClayPeak))),
                new SurfaceEloResponse(Surface.Grass, new EloResponse(1300, 25, Last, null))
            ],
            elo.Surfaces);
    }

    [Fact]
    public async Task GetElo_PlayerWithoutCountedMatch_HasNoRating()
    {
        await SaveAsync(new Player { Id = 1, LastName = "Martin" });

        var elo = await GetAsync<PlayerEloResponse>("/players/1/elo");

        Assert.Null(elo.Overall);
        Assert.Empty(elo.Surfaces);
    }

    [Fact]
    public async Task GetElo_UnknownPlayer_ReturnsNotFound()
    {
        await AssertProblemAsync("/players/999/elo", HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("", new[] { "2024-B", "2024-A", "2025-C" })]
    [InlineData("?surface=Grass", new[] { "2024-A" })]
    [InlineData("?surface=Hard", new string[0])]
    public async Task GetHistory_ReturnsTournamentsOfThePlayerFromTheOldest(string query, string[] expectedIds)
    {
        await SaveAsync(
            new Player { Id = 1, LastName = "Martin" },
            new Player { Id = 2 },
            // Same day: the number of matches played gives the order.
            CreateTournament("2024-A", new DateOnly(2024, 6, 10), Surface.Grass),
            CreateTournament("2024-B", new DateOnly(2024, 6, 10), Surface.Clay),
            CreateTournament("2025-C", new DateOnly(2025, 2, 3), Surface.Carpet),
            CreateHistoryEntry(1, "2025-C", 1320, 9, null, null),
            CreateHistoryEntry(1, "2024-A", 1290, 7, 1250, 2),
            CreateHistoryEntry(1, "2024-B", 1300, 5, 1280, 3),
            CreateHistoryEntry(2, "2024-A", 1100, 1, 1100, 1));

        var history = await GetAsync<PlayerEloHistoryResponse>($"/players/1/elo/history{query}");

        Assert.Equal("Martin", history.LastName);
        Assert.Equal(expectedIds, history.Points.Select(p => p.TournamentId));
    }

    [Fact]
    public async Task GetHistory_ReturnsBothRatings()
    {
        await SaveAsync(
            new Player { Id = 1 },
            CreateTournament("2024-A", new DateOnly(2024, 6, 10), Surface.Grass),
            CreateTournament("2025-C", new DateOnly(2025, 2, 3), null),
            CreateHistoryEntry(1, "2024-A", 1290.26, 7, 1250.74, 2),
            CreateHistoryEntry(1, "2025-C", 1320, 9, null, null));

        var history = await GetAsync<PlayerEloHistoryResponse>("/players/1/elo/history");

        Assert.Equal(
            [
                new EloHistoryPointResponse("2024-A", "Open 2024-A", new DateOnly(2024, 6, 10), Surface.Grass, 1290.3, 7, 1250.7, 2),
                new EloHistoryPointResponse("2025-C", "Open 2025-C", new DateOnly(2025, 2, 3), null, 1320, 9, null, null)
            ],
            history.Points);
    }

    [Fact]
    public async Task GetHistory_PlayerWithoutCountedMatch_IsEmpty()
    {
        await SaveAsync(new Player { Id = 1 });

        Assert.Empty((await GetAsync<PlayerEloHistoryResponse>("/players/1/elo/history")).Points);
    }

    [Theory]
    [InlineData("/players/999/elo/history", HttpStatusCode.NotFound)]
    [InlineData("/players/1/elo/history?surface=Carpet", HttpStatusCode.BadRequest)]
    public async Task GetHistory_InvalidRequest_ReturnsProblem(string url, HttpStatusCode expectedStatus)
    {
        await AssertProblemAsync(url, expectedStatus);
    }

    private static Tournament CreateTournament(string id, DateOnly startDate, Surface? surface) => new()
    {
        Id = id,
        Name = $"Open {id}",
        Season = startDate.Year,
        Level = TournamentLevel.Tour,
        StartDate = startDate,
        Surface = surface
    };

    private static PlayerRatingHistoryEntry CreateHistoryEntry(
        int playerId,
        string tournamentId,
        double rating,
        int matchesPlayed,
        double? surfaceRating,
        int? surfaceMatchesPlayed) => new()
    {
        PlayerId = playerId,
        TournamentId = tournamentId,
        Rating = rating,
        MatchesPlayed = matchesPlayed,
        SurfaceRating = surfaceRating,
        SurfaceMatchesPlayed = surfaceMatchesPlayed
    };

    private static PlayerRating CreateRating(int playerId, double rating, double peak, DateOnly peakDate) => new()
    {
        PlayerId = playerId,
        Rating = rating,
        MatchesPlayed = 50,
        LastTournamentDate = Last,
        PeakRating = peak,
        PeakTournamentDate = peakDate
    };

    private static PlayerSurfaceRating CreateSurfaceRating(
        int playerId,
        Surface surface,
        double rating,
        double? peak,
        DateOnly? peakDate) => new()
    {
        PlayerId = playerId,
        Surface = surface,
        Rating = rating,
        MatchesPlayed = 25,
        LastTournamentDate = Last,
        PeakRating = peak,
        PeakTournamentDate = peakDate
    };
}
