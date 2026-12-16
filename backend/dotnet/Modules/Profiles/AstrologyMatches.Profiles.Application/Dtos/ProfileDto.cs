namespace AstrologyMatches.Profiles.Application.Dtos;

/// <summary>
/// Анкета текущего пользователя с данными рождения.
/// </summary>
public record ProfileDto
{
    public Guid Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string Bio { get; init; } = string.Empty;

    public string Gender { get; init; } = string.Empty;

    public string Interests { get; init; } = string.Empty;

    public string LookingFor { get; init; } = string.Empty;

    public string ResidenceCity { get; init; } = string.Empty;

    /// <summary>
    /// null, пока пользователь не сохранил данные рождения.
    /// </summary>
    public BirthDataDto? BirthData { get; init; }
}
