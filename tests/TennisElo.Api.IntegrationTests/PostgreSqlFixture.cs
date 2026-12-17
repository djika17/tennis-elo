using Microsoft.EntityFrameworkCore;
using TennisElo.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace TennisElo.Api.IntegrationTests;

/// <summary>Starts a temporary PostgreSQL container, separate from the development database.</summary>
public class PostgreSqlFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17").Build();

    public string ConnectionString => _container.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        await using var context = CreateContext();
        await context.Database.MigrateAsync();
    }

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();

    public TennisEloDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<TennisEloDbContext>().UseNpgsql(ConnectionString).Options);

    public async Task ClearAsync()
    {
        await using var context = CreateContext();
        await context.Matches.ExecuteDeleteAsync();
        await context.Tournaments.ExecuteDeleteAsync();
        await context.Players.ExecuteDeleteAsync();
    }
}
