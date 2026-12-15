namespace AstrologyMatches.Astrology.Application.Contracts;

/// <summary>
/// Публичный API модуля Astrology для других модулей.
/// </summary>
public interface IAstrologyModuleApi
{
    /// <summary>
    /// Считает или обновляет совместимость двух пользователей.
    /// </summary>
    Task<CompatibilityContract> GetCompatibilityAsync(
        Guid userAId,
        Guid userBId,
        CancellationToken cancellationToken);
}
