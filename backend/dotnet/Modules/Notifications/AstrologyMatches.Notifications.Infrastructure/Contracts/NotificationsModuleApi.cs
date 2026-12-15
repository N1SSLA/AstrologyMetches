using AstrologyMatches.Notifications.Application;
using AstrologyMatches.Notifications.Application.Contracts;
using AstrologyMatches.Notifications.Domain;
using Microsoft.EntityFrameworkCore;

namespace AstrologyMatches.Notifications.Infrastructure.Contracts;

/// <summary>
/// Реализация публичного API модуля Notifications для других модулей.
/// </summary>
public class NotificationsModuleApi : INotificationsModuleApi
{
    private readonly INotificationsDbContext _dbContext;

    public NotificationsModuleApi(INotificationsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task CreateAsync(CreateNotificationRequest request, CancellationToken cancellationToken)
    {
        NotificationType type = ToNotificationType(request.Kind);

        if (request.SkipIfUnreadExists)
        {
            bool unreadExists = await _dbContext.Notifications.AnyAsync(
                n => n.RecipientId == request.RecipientId
                    && n.Type == type
                    && n.MatchId == request.MatchId
                    && n.ReadAt == null,
                cancellationToken);

            if (unreadExists)
            {
                return;
            }
        }

        var notification = new Notification(
            request.RecipientId,
            type,
            request.Title,
            request.Body,
            request.ActorId,
            request.MatchId,
            payload: null,
            DateTime.UtcNow);

        _dbContext.Notifications.Add(notification);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private static NotificationType ToNotificationType(NotificationKind kind)
    {
        return kind switch
        {
            NotificationKind.NewMatch => NotificationType.NewMatch,
            NotificationKind.NewMessage => NotificationType.NewMessage,
            NotificationKind.DateRecommendation => NotificationType.DateRecommendation,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Неизвестный тип уведомления.")
        };
    }
}
