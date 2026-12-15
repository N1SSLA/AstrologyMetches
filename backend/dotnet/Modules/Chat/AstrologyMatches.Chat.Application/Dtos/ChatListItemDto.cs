namespace AstrologyMatches.Chat.Application.Dtos;

/// <summary>
/// Элемент списка чатов: собеседник, последнее сообщение и число непрочитанных.
/// </summary>
/// <param name="PartnerName">Имя собеседника или null, если у него нет анкеты.</param>
/// <param name="LastActivityAt">Время последнего сообщения, а если сообщений нет — время мэтча.</param>
public record ChatListItemDto(
    Guid MatchId,
    Guid PartnerUserId,
    string? PartnerName,
    string? PartnerMainPhotoUrl,
    MessageDto? LastMessage,
    int UnreadCount,
    DateTime LastActivityAt);
