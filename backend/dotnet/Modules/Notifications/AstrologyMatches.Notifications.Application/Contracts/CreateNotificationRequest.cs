namespace AstrologyMatches.Notifications.Application.Contracts;

/// <summary>
/// Запрос другого модуля на создание уведомления.
/// </summary>
/// <param name="SkipIfUnreadExists">
/// Не создавать уведомление, если у получателя уже есть непрочитанное того же типа по тому же мэтчу.
/// Нужно чату, чтобы не слать уведомление на каждое сообщение.
/// </param>
public record CreateNotificationRequest(
    Guid RecipientId,
    NotificationKind Kind,
    string Title,
    string Body,
    Guid? ActorId = null,
    Guid? MatchId = null,
    bool SkipIfUnreadExists = false);
