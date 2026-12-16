using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TennisElo.Core.Players;

namespace TennisElo.Infrastructure.Persistence.Configurations;

internal class PlayerConfiguration : IEntityTypeConfiguration<Player>
{
    public void Configure(EntityTypeBuilder<Player> builder)
    {
        // The id comes from the source data, not from the database.
        builder.Property(p => p.Id).ValueGeneratedNever();
        builder.Property(p => p.FirstName).HasMaxLength(100);
        builder.Property(p => p.LastName).HasMaxLength(100);
        builder.Property(p => p.Hand).HasConversion<string>().HasMaxLength(20);
        builder.Property(p => p.CountryCode).HasMaxLength(3);
    }
}
