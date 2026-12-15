using AstrologyMatches.Matching.Application;
using AstrologyMatches.Matching.Domain;
using Microsoft.EntityFrameworkCore;

namespace AstrologyMatches.Matching.Infrastructure.Persistence;

public class MatchingDbContext : DbContext, IMatchingDbContext
{
    public const string SchemaName = "matching";

    public MatchingDbContext(DbContextOptions<MatchingDbContext> options) : base(options)
    {
    }

    public DbSet<Swipe> Swipes => Set<Swipe>();

    public DbSet<Match> Matches => Set<Match>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(SchemaName);
        modelBuilder.ApplyConfiguration(new SwipeConfiguration());
        modelBuilder.ApplyConfiguration(new MatchConfiguration());
    }
}
