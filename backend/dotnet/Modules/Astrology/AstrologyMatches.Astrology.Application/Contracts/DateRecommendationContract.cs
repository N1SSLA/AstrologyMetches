namespace AstrologyMatches.Astrology.Application.Contracts;

/// <summary>
/// Благоприятный день для свидания пары.
/// </summary>
/// <param name="Score">Оценка дня от 0 до 100: чем выше, тем лучше.</param>
/// <param name="Reason">Короткое объяснение для пользователя, например «Венера в трине к Луне обоих».</param>
public record DateRecommendationContract(DateOnly Date, int Score, string Reason);
