namespace AstrologyMatches.Astrology.Application.Contracts;

/// <summary>
/// Уже посчитанная совместимость пары: итоговый % и короткое описание.
/// </summary>
public record SavedCompatibilityContract(int MatchPercent, string Description);
