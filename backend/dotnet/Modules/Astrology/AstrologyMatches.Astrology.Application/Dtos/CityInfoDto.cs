namespace AstrologyMatches.Astrology.Application.Dtos;

/// <summary>
/// Координаты и часовой пояс города для автозаполнения данных рождения.
/// </summary>
public record CityInfoDto
{
    public string City { get; init; } = string.Empty;

    public double Lat { get; init; }

    public double Lng { get; init; }

    public string TimeZone { get; init; } = string.Empty;
}
