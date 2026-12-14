namespace AstrologyMatches.Profiles.Application.Contracts;

/// <summary>
/// Данные рождения, которые модуль Profiles отдаёт другим модулям.
/// </summary>
public record BirthDataContract
{
    public string Name { get; init; } = string.Empty;

    public DateOnly DateOfBirth { get; init; }

    public TimeOnly? TimeOfBirth { get; init; }

    public string City { get; init; } = string.Empty;

    public string TimeZone { get; init; } = string.Empty;

    public bool HideBirthTime { get; init; }
}
