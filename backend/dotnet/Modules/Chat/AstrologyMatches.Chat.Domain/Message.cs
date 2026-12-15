using AstrologyMatches.Shared.Exceptions;

namespace AstrologyMatches.Chat.Domain;

/// <summary>
/// Сообщение в чате.
/// </summary>
public class Message
{
    public const int MaxBodyLength = 2000;

    public Guid Id { get; private set; }

    public Guid ChatId { get; private set; }

    /// <summary>
    /// Id отправителя (из модуля Users).
    /// </summary>
    public Guid SenderId { get; private set; }

    public string Body { get; private set; } = string.Empty;

    public DateTime SentAt { get; private set; }

    /// <summary>
    /// Когда собеседник прочитал сообщение; null — ещё не прочитано.
    /// </summary>
    public DateTime? ReadAt { get; private set; }

    // Нужен EF Core, чтобы создавать объект при чтении из БД
    private Message()
    {
    }

    public Message(Guid chatId, Guid senderId, string? body, DateTime sentAt)
    {
        string trimmedBody = body?.Trim() ?? string.Empty;

        if (trimmedBody.Length == 0)
        {
            throw new ValidationException("Сообщение не может быть пустым.");
        }

        if (trimmedBody.Length > MaxBodyLength)
        {
            throw new ValidationException($"Сообщение не может быть длиннее {MaxBodyLength} символов.");
        }

        Id = Guid.NewGuid();
        ChatId = chatId;
        SenderId = senderId;
        Body = trimmedBody;
        SentAt = sentAt;
    }

    /// <summary>
    /// Отмечает сообщение прочитанным. Повторный вызов не меняет время первого прочтения.
    /// </summary>
    public void MarkAsRead(DateTime now)
    {
        if (ReadAt != null)
        {
            return;
        }

        ReadAt = now;
    }
}
