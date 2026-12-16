using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TennisElo.Core.Tournaments;

namespace TennisElo.Infrastructure.Persistence.Configurations;

internal class TournamentConfiguration : IEntityTypeConfiguration<Tournament>
{
    public void Configure(EntityTypeBuilder<Tournament> builder)
    {
        builder.Property(t => t.Id).HasMaxLength(50);
        builder.Property(t => t.Name).HasMaxLength(100);
        builder.Property(t => t.Surface).HasConversion<string>().HasMaxLength(20);
        builder.Property(t => t.Level).HasConversion<string>().HasMaxLength(20);

        builder.HasIndex(t => t.StartDate);
    }
}
