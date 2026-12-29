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
