namespace AstrologyMatches.Notifications.Application.Dtos;

/// <summary>
/// Уведомление для экрана уведомлений.
/// </summary>
/// <param name="Type">NewMatch, NewLike, NewMessage или DateRecommendation. Строкой, а не числом, чтобы фронту не расшифровывать enum.</param>
public record NotificationDto(
    Guid Id,
    string Type,
    string Title,
    string Body,
    Guid? ActorId,
    Guid? MatchId,
    DateTime CreatedAt,
    bool IsRead);
