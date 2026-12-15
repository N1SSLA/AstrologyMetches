namespace AstrologyMatches.Matching.Application.Services;

/// <summary>
/// Рекомендации дней для свидания парам с мэтчем.
/// </summary>
public interface IDateRecommendationService
{
    /// <summary>
    /// Для каждой пары с активным мэтчем ищет лучший день на ближайшую неделю и уведомляет об этом обоих.
    /// </summary>
    Task SendRecommendationsAsync(DateOnly today, CancellationToken cancellationToken);
}
