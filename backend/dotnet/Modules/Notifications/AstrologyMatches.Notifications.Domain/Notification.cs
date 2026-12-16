using AstrologyMatches.Shared.Exceptions;

namespace AstrologyMatches.Notifications.Domain;

/// <summary>
/// Уведомление пользователю внутри приложения: новый мэтч, лайк, новое сообщение, рекомендация дня для свидания.
/// </summary>
public class Notification
{
    public const int TitleMaxLength = 100;
    public const int BodyMaxLength = 500;

    public Guid Id { get; private set; }

    /// <summary>
    /// Id пользователя (из модуля Users), которому адресовано уведомление.
    /// </summary>
    public Guid RecipientId { get; private set; }

    /// <summary>
    /// Id пользователя, из-за которого пришло уведомление (кто лайкнул, кто написал). Для рекомендаций — null.
    /// </summary>
    public Guid? ActorId { get; private set; }

    public Guid? MatchId { get; private set; }

    public NotificationType Type { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string Body { get; private set; } = string.Empty;

    /// <summary>
    /// Дополнительные данные для фронта в формате JSON, например {"matchId":"…"}.
    /// </summary>
    public string? Payload { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime? ReadAt { get; private set; }

    public DateTime? PushSentAt { get; private set; }

    public bool IsRead => ReadAt != null;

    // Нужен EF Core, чтобы создавать объект при чтении из БД
    private Notification()
    {
    }

    public Notification(
        Guid recipientId,
        NotificationType type,
        string title,
        string body,
        Guid? actorId,
        Guid? matchId,
        string? payload,
        DateTime createdAt)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Length > TitleMaxLength)
        {
            throw new ValidationException($"Заголовок уведомления должен быть непустым и не длиннее {TitleMaxLength} символов.");
        }

        if (string.IsNullOrWhiteSpace(body) || body.Length > BodyMaxLength)
        {
            throw new ValidationException($"Текст уведомления должен быть непустым и не длиннее {BodyMaxLength} символов.");
        }

        Id = Guid.NewGuid();
        RecipientId = recipientId;
        Type = type;
        Title = title;
        Body = body;
        ActorId = actorId;
        MatchId = matchId;
        Payload = payload;
        CreatedAt = createdAt;
    }

    /// <summary>
    /// Отмечает уведомление прочитанным. Повторный вызов не меняет время первого прочтения.
    /// </summary>
    public void MarkAsRead(DateTime now)
    {
        if (IsRead)
        {
            return;
        }

        ReadAt = now;
    }
}
