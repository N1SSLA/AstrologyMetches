namespace AstrologyMatches.Notifications.Application.Contracts;

/// <summary>
/// Публичный API модуля Notifications для других модулей (Matching, Chat).
/// </summary>
public interface INotificationsModuleApi
{
    /// <summary>
    /// Создаёт уведомление получателю.
    /// </summary>
    Task CreateAsync(CreateNotificationRequest request, CancellationToken cancellationToken);
}
