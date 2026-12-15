namespace AstrologyMatches.Chat.Application.Dtos;

/// <summary>
/// Элемент списка чатов: собеседник, % совместимости, последнее сообщение и число непрочитанных.
/// </summary>
/// <param name="PartnerProfileId">Id анкеты собеседника (для api/profiles/{profileId}/...) или null, если анкеты нет.</param>
/// <param name="PartnerName">Имя собеседника или null, если у него нет анкеты.</param>
/// <param name="CompatibilityPercent">Совместимость пары 0–100 или null, если её ещё не считали.</param>
/// <param name="LastActivityAt">Время последнего сообщения, а если сообщений нет — время мэтча.</param>
public record ChatListItemDto(
    Guid MatchId,
    Guid PartnerUserId,
    Guid? PartnerProfileId,
    string? PartnerName,
    string? PartnerMainPhotoUrl,
    int? CompatibilityPercent,
    MessageDto? LastMessage,
    int UnreadCount,
    DateTime LastActivityAt);
