using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TennisElo.Core.Matches;

namespace TennisElo.Infrastructure.Persistence.Configurations;

internal class MatchConfiguration : IEntityTypeConfiguration<Match>
{
    public void Configure(EntityTypeBuilder<Match> builder)
    {
        builder.Property(m => m.Round).HasConversion<string>().HasMaxLength(20);
        builder.Property(m => m.Outcome).HasConversion<string>().HasMaxLength(20);
        builder.Property(m => m.Score).HasMaxLength(100);

        // Natural key of the source: prevents duplicates when the import runs again.
        builder.HasIndex(m => new { m.TournamentId, m.MatchNumber }).IsUnique();

        // Deleting a player or a tournament must not silently delete match history.
        // EF Core creates the indexes on WinnerId and LoserId from these foreign keys.
        builder.HasOne(m => m.Tournament).WithMany().HasForeignKey(m => m.TournamentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(m => m.Winner).WithMany().HasForeignKey(m => m.WinnerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(m => m.Loser).WithMany().HasForeignKey(m => m.LoserId).OnDelete(DeleteBehavior.Restrict);
    }
}
