namespace AstrologyMatches.Astrology.Application.Contracts;

/// <summary>
/// Уже посчитанная совместимость пары: итоговый %, описание и аспекты.
/// </summary>
public record SavedCompatibilityContract(int MatchPercent, string Description)
{
    public IReadOnlyList<CompatibilityAspectContract> Aspects { get; init; } = Array.Empty<CompatibilityAspectContract>();
}
