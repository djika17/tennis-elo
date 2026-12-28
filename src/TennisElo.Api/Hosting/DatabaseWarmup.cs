using TennisElo.Api.Common;
using TennisElo.Api.EloRanking;

namespace TennisElo.Api.Hosting;

/// <summary>
/// Runs one real query before the API accepts requests, so that the first visitor does not wait for the
/// database connection and the EF Core model. A failure is only logged: the database may come back later.
/// </summary>
public class DatabaseWarmup(IServiceScopeFactory scopeFactory, ILogger<DatabaseWarmup> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<EloRankingService>()
                .GetRankingAsync(surface: null, includeInactive: false, page: 1, Paging.DefaultPageSize, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(exception, "The database did not answer during startup.");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
