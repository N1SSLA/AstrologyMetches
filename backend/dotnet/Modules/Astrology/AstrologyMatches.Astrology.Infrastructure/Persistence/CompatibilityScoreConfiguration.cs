using AstrologyMatches.Astrology.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AstrologyMatches.Astrology.Infrastructure.Persistence;

public class CompatibilityScoreConfiguration : IEntityTypeConfiguration<CompatibilityScore>
{
    public void Configure(EntityTypeBuilder<CompatibilityScore> builder)
    {
        builder.ToTable("compatibility_scores");

        builder.HasKey(score => score.CompatibilityReportId);
        builder.Property(score => score.CompatibilityReportId).ValueGeneratedNever();

        builder.Property(score => score.Description).HasMaxLength(200).IsRequired();
    }
}
