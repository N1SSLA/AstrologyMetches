using AstrologyMatches.Chat.Application.Dtos;

namespace AstrologyMatches.Chat.Application.Services;

/// <summary>
/// Переписка между участниками мэтча. Чат ищем по matchId: фронт знает мэтч сразу после свайпа,
/// а сам чат появляется только с первым сообщением.
/// </summary>
public interface IChatService
{
    /// <summary>
    /// Проверяет, что пользователь — участник активного мэтча, иначе бросает ForbiddenException.
    /// </summary>
    Task EnsureCanAccessAsync(Guid userId, Guid matchId, CancellationToken cancellationToken);

    /// <summary>
    /// true, если мэтч уже разорван и чат закрыт. Спрашивать может только участник мэтча, иначе ForbiddenException.
    /// </summary>
    Task<bool> IsChatClosedAsync(Guid userId, Guid matchId, CancellationToken cancellationToken);

    /// <summary>
    /// Сохраняет сообщение (при первом сообщении создаёт чат) и уведомляет собеседника.
    /// </summary>
    Task<MessageDto> SendMessageAsync(Guid userId, Guid matchId, string? body, CancellationToken cancellationToken);

    /// <summary>
    /// Чаты пользователя по всем активным мэтчам, сначала с самой свежей активностью.
    /// </summary>
    Task<IReadOnlyList<ChatListItemDto>> GetChatsAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Страница истории: не больше limit сообщений, отправленных раньше before, по возрастанию времени.
    /// </summary>
    Task<IReadOnlyList<MessageDto>> GetMessagesAsync(
        Guid userId,
        Guid matchId,
        DateTime? before,
        int limit,
        CancellationToken cancellationToken);

    /// <summary>
    /// Отмечает прочитанными все сообщения собеседника в чате.
    /// </summary>
    Task MarkAsReadAsync(Guid userId, Guid matchId, CancellationToken cancellationToken);
}
