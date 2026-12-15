using AstrologyMatches.Astrology.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AstrologyMatches.Astrology.Infrastructure.Persistence;

public class CompatibilityAspectConfiguration : IEntityTypeConfiguration<CompatibilityAspect>
{
    public void Configure(EntityTypeBuilder<CompatibilityAspect> builder)
    {
        builder.ToTable("compatibility_aspects");

        builder.HasKey(aspect => aspect.Id);
        builder.Property(aspect => aspect.Id).ValueGeneratedNever();

        builder.Property(aspect => aspect.Title).HasMaxLength(200).IsRequired();
        builder.Property(aspect => aspect.Description).IsRequired();
        builder.Property(aspect => aspect.Orb).IsRequired();
        builder.Property(aspect => aspect.Position).IsRequired();

        builder.HasIndex(aspect => new { aspect.CompatibilityReportId, aspect.Position });
    }
}
