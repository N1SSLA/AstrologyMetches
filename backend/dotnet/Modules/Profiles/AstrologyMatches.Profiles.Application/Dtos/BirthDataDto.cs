namespace AstrologyMatches.Profiles.Application.Dtos;

/// <summary>
/// Данные рождения для клиента.
/// </summary>
public record BirthDataDto
{
    public DateOnly DateOfBirth { get; init; }

    public TimeOnly? TimeOfBirth { get; init; }

    public string City { get; init; } = string.Empty;

    /// <summary>
    /// Часовой пояс в формате IANA, например Europe/Moscow.
    /// </summary>
    public string TimeZone { get; init; } = string.Empty;

    public bool HideBirthTime { get; init; }
}
