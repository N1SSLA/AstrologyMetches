using AstrologyMatches.Astrology.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AstrologyMatches.Astrology.Infrastructure.Persistence;

public class NatalPositionConfiguration : IEntityTypeConfiguration<NatalPosition>
{
    public void Configure(EntityTypeBuilder<NatalPosition> builder)
    {
        builder.ToTable("natal_positions");

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();

        builder.Property(p => p.Planet).HasMaxLength(50).IsRequired();
        builder.Property(p => p.Sign).HasMaxLength(50).IsRequired();
        builder.Property(p => p.Element).HasMaxLength(50).IsRequired();
    }
}
