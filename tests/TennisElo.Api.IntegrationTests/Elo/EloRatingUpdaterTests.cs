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
                StartDate = StartDate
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
        Assert.Equal(1565.6632, ratings[0].Rating, 4);
        Assert.Equal(1434.3368, ratings[1].Rating, 4);
        Assert.All(ratings, r => Assert.Equal(1, r.MatchesPlayed));
        Assert.All(ratings, r => Assert.Equal(StartDate, r.LastTournamentDate));
    }

    [Fact]
    public async Task UpdateAsync_RunTwice_ReturnsSameRatings()
    {
        await UpdateAsync();
        var first = await GetRatingsAsync();

        await UpdateAsync();
        var second = await GetRatingsAsync();

        Assert.Equal(first.Select(r => (r.PlayerId, r.Rating)), second.Select(r => (r.PlayerId, r.Rating)));
    }

    [Fact]
    public async Task UpdateAsync_CorrectedMatch_ReplacesRatings()
    {
        await UpdateAsync();
        await using (var context = database.CreateContext())
        {
            var match = await context.Matches.SingleAsync(m => m.MatchNumber == 1);
            (match.WinnerId, match.LoserId) = (2, 3);
            await context.SaveChangesAsync();
        }

        await UpdateAsync();

        // Player 1 has no counted match left, so their old rating must disappear.
        var ratings = await GetRatingsAsync();
        Assert.Equal([2, 3], ratings.Select(r => r.PlayerId));
        Assert.Equal(1565.6632, ratings[0].Rating, 4);
    }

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

    private static Match CreateMatch(int number, Round round, int winnerId, int loserId, MatchOutcome outcome) => new()
    {
        TournamentId = "2025-416",
        MatchNumber = number,
        Round = round,
        WinnerId = winnerId,
        LoserId = loserId,
        BestOf = 3,
        Outcome = outcome
    };
}
