using AstrologyMatches.Astrology.Application;
using AstrologyMatches.Astrology.Domain;
using Microsoft.EntityFrameworkCore;

namespace AstrologyMatches.Astrology.Infrastructure.Persistence;

public class AstrologyDbContext : DbContext, IAstrologyDbContext
{
    public const string SchemaName = "astrology";

    public AstrologyDbContext(DbContextOptions<AstrologyDbContext> options) : base(options)
    {
    }

    public DbSet<NatalChart> NatalCharts => Set<NatalChart>();

    public DbSet<CompatibilityReport> CompatibilityReports => Set<CompatibilityReport>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(SchemaName);
        modelBuilder.ApplyConfiguration(new NatalChartConfiguration());
        modelBuilder.ApplyConfiguration(new NatalPositionConfiguration());
        modelBuilder.ApplyConfiguration(new CompatibilityReportConfiguration());
        modelBuilder.ApplyConfiguration(new CompatibilityScoreConfiguration());
        modelBuilder.ApplyConfiguration(new CompatibilityAspectConfiguration());
    }
}
