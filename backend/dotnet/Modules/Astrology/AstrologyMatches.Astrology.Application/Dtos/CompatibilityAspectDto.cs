namespace AstrologyMatches.Astrology.Application.Dtos;

/// <summary>
/// Аспект совместимости для клиента.
/// </summary>
public record CompatibilityAspectDto
{
    public string Title { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public bool IsHarmonious { get; init; }

    public bool IsPassionSpark { get; init; }

    public double Orb { get; init; }
}
