namespace AstrologyMatches.Chat.Application.Dtos;

/// <summary>
/// Данные события ChatClosed: какой чат закрыт после размэтча.
/// </summary>
public record ChatClosedDto(Guid MatchId);
