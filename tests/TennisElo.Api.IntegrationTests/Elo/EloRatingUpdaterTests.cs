using Microsoft.EntityFrameworkCore;
using TennisElo.Core.Elo;
using TennisElo.Core.Matches;
using TennisElo.Core.Players;
using TennisElo.Core.Tournaments;
using TennisElo.Infrastructure.Elo;

namespace TennisElo.Api.IntegrationTests.Elo;

[Collection(PostgreSqlCollection.Name)]
public sealed class EloRatingUpdaterTests(PostgreSqlFixture database) : IAsyncLifetime
{
    private static readonly DateOnly StartDate = new(2025, 5, 7);

    public async Task InitializeAsync()
    {
        await database.ClearAsync();

        await using var context = database.CreateContext();
        context.AddRange(
            new Player { Id = 1 },
            new Player { Id = 2 },
            new Player { Id = 3 },
            new Tournament
            {
                Id = "2025-416",
                Name = "Rome",
                Season = 2025,
                Level = TournamentLevel.Masters,
                StartDate = StartDate,
                Surface = Surface.Clay
            },
            CreateMatch(1, Round.SemiFinal, winnerId: 1, loserId: 2, MatchOutcome.Completed),
            CreateMatch(2, Round.Final, winnerId: 3, loserId: 1, MatchOutcome.Walkover));
        await context.SaveChangesAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task UpdateAsync_StoresOneRatingPerRatedPlayer()
    {
        Assert.Equal(2, await UpdateAsync());

        // Player 3 only has a walkover, which does not count.
        var ratings = await GetRatingsAsync();
        Assert.Equal([1, 2], ratings.Select(r => r.PlayerId));
        Assert.Equal(1265.6632, ratings[0].Rating, 4);
        Assert.Equal(1134.3368, ratings[1].Rating, 4);
        Assert.All(ratings, r => Assert.Equal(1, r.MatchesPlayed));
        Assert.All(ratings, r => Assert.Equal(StartDate, r.LastTournamentDate));
    }

    [Fact]
    public async Task UpdateAsync_StoresOneRatingPerPlayerAndRatedSurface()
    {
        await SaveTournamentAsync("2025-500", Surface.Grass, winnerId: 2, loserId: 1);
        await SaveTournamentAsync("2025-600", Surface.Carpet, winnerId: 2, loserId: 1);
        await SaveTournamentAsync("2025-700", null, winnerId: 2, loserId: 1);

        await UpdateAsync();

        // Carpet and unknown surfaces only count in the overall rating.
        var surfaceRatings = await GetSurfaceRatingsAsync();
        Assert.Equal(
            [(1, Surface.Clay, 1265.7), (1, Surface.Grass, 1134.3), (2, Surface.Clay, 1134.3), (2, Surface.Grass, 1265.7)],
            surfaceRatings.Select(r => (r.PlayerId, r.Surface, Math.Round(r.Rating, 1))));
        Assert.All(surfaceRatings, r => Assert.Equal(1, r.MatchesPlayed));
        Assert.All(await GetRatingsAsync(), r => Assert.Equal(4, r.MatchesPlayed));
    }

    [Fact]
    public async Task UpdateAsync_StoresPeaksOverallAndBySurface()
    {
        // 1 match on clay and 20 on grass: enough for an overall peak, but not for a surface peak.
        for (var i = 1; i <= 20; i++)
        {
            await SaveTournamentAsync($"2025-6{i:00}", Surface.Grass, winnerId: 1, loserId: 2);
        }

        await UpdateAsync();

        var rating = (await GetRatingsAsync())[0];
        Assert.Equal((rating.Rating, StartDate.AddDays(30)), (rating.PeakRating, rating.PeakTournamentDate));
        Assert.All(await GetSurfaceRatingsAsync(), r => Assert.Equal((null, null), (r.PeakRating, r.PeakTournamentDate)));

        await SaveTournamentAsync("2025-700", Surface.Grass, winnerId: 1, loserId: 2);
        await UpdateAsync();

        var grass = (await GetSurfaceRatingsAsync()).Single(r => r.PlayerId == 1 && r.Surface == Surface.Grass);
        Assert.Equal((grass.Rating, StartDate.AddDays(30)), (grass.PeakRating, grass.PeakTournamentDate));
    }

    [Fact]
    public async Task UpdateAsync_StoresBothRatingsAfterEachTournament()
    {
        await SaveTournamentAsync("2025-500", Surface.Grass, winnerId: 1, loserId: 2);
        await SaveTournamentAsync("2025-600", Surface.Carpet, winnerId: 1, loserId: 2);
        await SaveTournamentAsync("2025-700", null, winnerId: 1, loserId: 2);

        await UpdateAsync();
        // A second run replaces the history instead of adding to it.
        await UpdateAsync();

        await using var context = database.CreateContext();
        var history = await context.PlayerRatingHistory.Where(e => e.PlayerId == 1).OrderBy(e => e.MatchesPlayed).ToListAsync();
        // Each surface starts from 1200, and carpet or an unknown surface has no rating of its own.
        Assert.Equal(
            [
                ("2025-416", 1, 1265.7, 1),
                ("2025-500", 2, 1265.7, 1),
                ("2025-600", 3, null, null),
                ("2025-700", 4, (double?)null, (int?)null)
            ],
            history.Select(e => (e.TournamentId, e.MatchesPlayed, OneDecimal(e.SurfaceRating), e.SurfaceMatchesPlayed)));
        Assert.Equal((await GetRatingsAsync())[0].Rating, history[^1].Rating);
    }

    [Fact]
    public async Task UpdateAsync_RunTwice_ReturnsSameRatings()
    {
        await UpdateAsync();
        var first = await GetRatingsAsync();
        var firstBySurface = await GetSurfaceRatingsAsync();

        await UpdateAsync();
        var second = await GetRatingsAsync();

        Assert.Equal(first.Select(r => (r.PlayerId, r.Rating)), second.Select(r => (r.PlayerId, r.Rating)));
        Assert.Equal(
            firstBySurface.Select(r => (r.PlayerId, r.Surface, r.Rating)),
            (await GetSurfaceRatingsAsync()).Select(r => (r.PlayerId, r.Surface, r.Rating)));
    }

    [Fact]
    public async Task UpdateAsync_CorrectedMatch_ReplacesRatings()
    {
        await UpdateAsync();
        await using (var context = database.CreateContext())
        {
            var match = await context.Matches.SingleAsync(m => m.TournamentId == "2025-416" && m.MatchNumber == 1);
            (match.WinnerId, match.LoserId) = (2, 3);
            await context.SaveChangesAsync();
        }

        await UpdateAsync();

        // Player 1 has no counted match left, so their old rating must disappear.
        var ratings = await GetRatingsAsync();
        Assert.Equal([2, 3], ratings.Select(r => r.PlayerId));
        Assert.Equal([2, 3], (await GetSurfaceRatingsAsync()).Select(r => r.PlayerId));
        Assert.Equal(1265.6632, ratings[0].Rating, 4);
    }

    private static double? OneDecimal(double? rating) => rating is { } value ? Math.Round(value, 1) : null;

    private async Task<int> UpdateAsync()
    {
        await using var context = database.CreateContext();
        return await new EloRatingUpdater(context).UpdateAsync();
    }

    private async Task<List<PlayerRating>> GetRatingsAsync()
    {
        await using var context = database.CreateContext();
        return await context.PlayerRatings.OrderBy(r => r.PlayerId).ToListAsync();
    }

    private async Task<List<PlayerSurfaceRating>> GetSurfaceRatingsAsync()
    {
        await using var context = database.CreateContext();
        return await context.PlayerSurfaceRatings.OrderBy(r => r.PlayerId).ThenBy(r => r.Surface).ToListAsync();
    }

    private async Task SaveTournamentAsync(string id, Surface? surface, int winnerId, int loserId)
    {
        await using var context = database.CreateContext();
        context.AddRange(
            new Tournament
            {
                Id = id,
                Name = id,
                Season = 2025,
                Level = TournamentLevel.Tour,
                StartDate = StartDate.AddDays(30),
                Surface = surface
            },
            CreateMatch(1, Round.Final, winnerId, loserId, MatchOutcome.Completed, id));
        await context.SaveChangesAsync();
    }

    private static Match CreateMatch(
        int number,
        Round round,
        int winnerId,
        int loserId,
        MatchOutcome outcome,
        string tournamentId = "2025-416") => new()
    {
        TournamentId = tournamentId,
        MatchNumber = number,
        Round = round,
        WinnerId = winnerId,
        LoserId = loserId,
        BestOf = 3,
        Outcome = outcome
    };
}
