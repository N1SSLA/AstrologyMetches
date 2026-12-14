namespace AstrologyMatches.Astrology.Application.Dtos;

/// <summary>
/// Положение планеты для клиента.
/// </summary>
public record PlanetPositionDto
{
    /// <summary>
    /// Код знака зодиака, например Leo.
    /// </summary>
    public string Sign { get; init; } = string.Empty;

    /// <summary>
    /// Стихия: Fire, Earth, Air, Water.
    /// </summary>
    public string Element { get; init; } = string.Empty;
}
