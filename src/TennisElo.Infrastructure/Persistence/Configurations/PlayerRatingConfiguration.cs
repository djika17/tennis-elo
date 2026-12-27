using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TennisElo.Core.Elo;

namespace TennisElo.Infrastructure.Persistence.Configurations;

internal class PlayerRatingConfiguration : IEntityTypeConfiguration<PlayerRating>
{
    public void Configure(EntityTypeBuilder<PlayerRating> builder)
    {
        // The player id is also the primary key: a player cannot have two ratings.
        builder.HasKey(r => r.PlayerId);

        // Unlike matches, ratings can be computed again, so they are deleted with their player.
        builder.HasOne(r => r.Player).WithOne().HasForeignKey<PlayerRating>(r => r.PlayerId).OnDelete(DeleteBehavior.Cascade);
    }
}
