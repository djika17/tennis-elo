using Microsoft.EntityFrameworkCore;
using TennisElo.Core.Elo;
using TennisElo.Core.Matches;
using TennisElo.Core.Players;
using TennisElo.Core.Tournaments;

namespace TennisElo.Infrastructure.Persistence;

public class TennisEloDbContext(DbContextOptions<TennisEloDbContext> options) : DbContext(options)
{
    public DbSet<Player> Players => Set<Player>();

    public DbSet<Tournament> Tournaments => Set<Tournament>();

    public DbSet<Match> Matches => Set<Match>();

    public DbSet<PlayerRating> PlayerRatings => Set<PlayerRating>();

    public DbSet<PlayerSurfaceRating> PlayerSurfaceRatings => Set<PlayerSurfaceRating>();

    public DbSet<PlayerRatingHistoryEntry> PlayerRatingHistory => Set<PlayerRatingHistoryEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TennisEloDbContext).Assembly);
}
