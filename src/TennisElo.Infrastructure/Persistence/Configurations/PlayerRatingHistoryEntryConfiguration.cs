using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TennisElo.Core.Elo;

namespace TennisElo.Infrastructure.Persistence.Configurations;

internal class PlayerRatingHistoryEntryConfiguration : IEntityTypeConfiguration<PlayerRatingHistoryEntry>
{
    public void Configure(EntityTypeBuilder<PlayerRatingHistoryEntry> builder)
    {
        // Composite key, player first: it is also the index used to read the career of one player.
        builder.HasKey(e => new { e.PlayerId, e.TournamentId });

        // Ratings can be computed again, so they are deleted with their player or tournament.
        builder.HasOne(e => e.Player).WithMany().HasForeignKey(e => e.PlayerId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.Tournament).WithMany().HasForeignKey(e => e.TournamentId).OnDelete(DeleteBehavior.Cascade);
    }
}
