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

    /// <summary>
    /// Благоприятные дни для свидания пары в периоде [fromDate, fromDate + days), лучшие сверху.
    /// Пустой список — хороших дней нет.
    /// </summary>
    Task<IReadOnlyList<DateRecommendationContract>> GetDateRecommendationsAsync(
        Guid userAId,
        Guid userBId,
        DateOnly fromDate,
        int days,
        CancellationToken cancellationToken);

    /// <summary>
    /// Уже посчитанная совместимость пользователя с каждым из партнёров (ключ — Id партнёра).
    /// AstroService не вызывает; пар, для которых расчёта ещё не было, в словаре нет.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, SavedCompatibilityContract>> GetSavedCompatibilitiesAsync(
        Guid userId,
        IReadOnlyCollection<Guid> partnerUserIds,
        CancellationToken cancellationToken);
}
