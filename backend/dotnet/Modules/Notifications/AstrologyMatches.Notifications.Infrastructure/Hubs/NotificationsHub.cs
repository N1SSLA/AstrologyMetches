using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace AstrologyMatches.Notifications.Infrastructure.Hubs;

/// <summary>
/// Уведомления в реальном времени (/hubs/notifications). Методов у хаба нет: клиент только слушает
/// событие NotificationReceived. Хаб отдельный от чата, чтобы модули не зависели друг от друга.
/// </summary>
[Authorize]
public class NotificationsHub : Hub
{
    public const string NotificationReceivedEvent = "NotificationReceived";
}
