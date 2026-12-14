namespace AstrologyMatches.Astrology.Application.AstroService;

/// <summary>
/// Данные рождения в формате, который ждёт AstroService.
/// </summary>
public record AstroBirthData
{
    public string Name { get; init; } = string.Empty;

    public int Year { get; init; }

    public int Month { get; init; }

    public int Day { get; init; }

    /// <summary>
    /// null, если время рождения неизвестно.
    /// </summary>
    public int? Hour { get; init; }

    public int? Minute { get; init; }

    public string City { get; init; } = string.Empty;
}
