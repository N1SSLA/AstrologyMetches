using AstrologyMatches.Astrology.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AstrologyMatches.Astrology.Infrastructure.Persistence;

public class CompatibilityReportConfiguration : IEntityTypeConfiguration<CompatibilityReport>
{
    public void Configure(EntityTypeBuilder<CompatibilityReport> builder)
    {
        builder.ToTable("compatibility_reports");

        builder.HasKey(report => report.Id);
        builder.Property(report => report.Id).ValueGeneratedNever();

        builder.HasIndex(report => new { report.UserAId, report.UserBId }).IsUnique();

        builder.HasOne(report => report.Score)
            .WithOne()
            .HasForeignKey<CompatibilityScore>(score => score.CompatibilityReportId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(report => report.Aspects)
            .WithOne()
            .HasForeignKey(aspect => aspect.CompatibilityReportId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
