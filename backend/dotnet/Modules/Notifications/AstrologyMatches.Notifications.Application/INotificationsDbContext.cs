using AstrologyMatches.Notifications.Domain;
using Microsoft.EntityFrameworkCore;

namespace AstrologyMatches.Notifications.Application;

/// <summary>
/// Доступ к таблицам модуля Notifications. Реализуется в Infrastructure (NotificationsDbContext).
/// </summary>
public interface INotificationsDbContext
{
    DbSet<Notification> Notifications { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
