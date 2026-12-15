using AstrologyMatches.Notifications.Application.Dtos;

namespace AstrologyMatches.Notifications.Application.Services;

/// <summary>
/// Уведомления текущего пользователя: список, счётчик и прочтение.
/// </summary>
public interface INotificationService
{
    /// <summary>
    /// Страница уведомлений пользователя, новые сверху.
    /// </summary>
    Task<PagedResult<NotificationDto>> GetMyAsync(Guid userId, int page, int pageSize, CancellationToken cancellationToken);

    Task<UnreadCountDto> GetUnreadCountAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Отмечает уведомление прочитанным. Чужое или несуществующее — NotFoundException.
    /// </summary>
    Task MarkAsReadAsync(Guid userId, Guid notificationId, CancellationToken cancellationToken);

    Task MarkAllAsReadAsync(Guid userId, CancellationToken cancellationToken);
}
