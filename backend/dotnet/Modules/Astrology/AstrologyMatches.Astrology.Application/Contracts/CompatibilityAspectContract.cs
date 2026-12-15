namespace AstrologyMatches.Astrology.Application.Contracts;

/// <summary>
/// Один аспект из отчёта совместимости.
/// </summary>
public record CompatibilityAspectContract
{
    public string Title { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public bool IsHarmonious { get; init; }

    public bool IsPassionSpark { get; init; }

    public double Orb { get; init; }
}
