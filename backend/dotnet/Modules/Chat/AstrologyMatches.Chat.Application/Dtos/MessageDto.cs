namespace AstrologyMatches.Chat.Application.Dtos;

/// <summary>
/// Сообщение чата.
/// </summary>
public record MessageDto(Guid Id, Guid ChatId, Guid SenderId, string Body, DateTime SentAt, DateTime? ReadAt);
