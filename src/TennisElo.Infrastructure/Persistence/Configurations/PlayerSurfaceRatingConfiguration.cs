using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TennisElo.Core.Elo;

namespace TennisElo.Infrastructure.Persistence.Configurations;

internal class PlayerSurfaceRatingConfiguration : IEntityTypeConfiguration<PlayerSurfaceRating>
{
    public void Configure(EntityTypeBuilder<PlayerSurfaceRating> builder)
    {
        // Composite key: a player has at most one rating per surface.
        builder.HasKey(r => new { r.PlayerId, r.Surface });
        builder.Property(r => r.Surface).HasConversion<string>().HasMaxLength(20);

        // Ratings can be computed again, so they are deleted with their player.
        builder.HasOne(r => r.Player).WithMany().HasForeignKey(r => r.PlayerId).OnDelete(DeleteBehavior.Cascade);
    }
}
