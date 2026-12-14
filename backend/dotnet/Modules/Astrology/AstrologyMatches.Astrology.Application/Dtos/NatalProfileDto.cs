namespace AstrologyMatches.Astrology.Application.Dtos;

/// <summary>
/// Натальная карта текущего пользователя для экрана профиля.
/// </summary>
public record NatalProfileDto
{
    public string City { get; init; } = string.Empty;

    public bool HasBirthTime { get; init; }

    public int FirePercent { get; init; }

    public int EarthPercent { get; init; }

    public int AirPercent { get; init; }

    public int WaterPercent { get; init; }

    public PlanetPositionDto? Sun { get; init; }

    public PlanetPositionDto? Moon { get; init; }

    /// <summary>
    /// null, если время рождения неизвестно.
    /// </summary>
    public PlanetPositionDto? Ascendant { get; init; }

    public PlanetPositionDto? Venus { get; init; }

    public PlanetPositionDto? Mars { get; init; }
}
