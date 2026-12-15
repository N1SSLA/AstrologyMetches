namespace AstrologyMatches.Astrology.Application.Contracts;

/// <summary>
/// Результат совместимости пары для других модулей.
/// </summary>
public record CompatibilityContract
{
    public Guid UserAId { get; init; }

    public Guid UserBId { get; init; }

    public int MatchPercent { get; init; }

    public string ScoreDescription { get; init; } = string.Empty;

    public DateTime CalculatedAt { get; init; }

    public IReadOnlyList<CompatibilityAspectContract> Aspects { get; init; } = Array.Empty<CompatibilityAspectContract>();
}
