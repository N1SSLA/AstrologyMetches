using AstrologyMatches.Notifications.Application;
using AstrologyMatches.Notifications.Domain;
using Microsoft.EntityFrameworkCore;

namespace AstrologyMatches.Notifications.Infrastructure.Persistence;

public class NotificationsDbContext : DbContext, INotificationsDbContext
{
    public const string SchemaName = "notifications";

    public NotificationsDbContext(DbContextOptions<NotificationsDbContext> options) : base(options)
    {
    }

    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(SchemaName);
        modelBuilder.ApplyConfiguration(new NotificationConfiguration());
    }
}
