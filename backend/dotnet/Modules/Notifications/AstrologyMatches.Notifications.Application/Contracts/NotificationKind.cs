namespace AstrologyMatches.Notifications.Application.Contracts;

/// <summary>
/// Тип уведомления для других модулей. Копия NotificationType из Domain,
/// чтобы Matching и Chat не ссылались на Domain модуля Notifications.
/// </summary>
public enum NotificationKind
{
    NewMatch,
    NewLike,
    NewMessage,
    DateRecommendation
}
