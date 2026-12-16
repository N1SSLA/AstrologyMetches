namespace AstrologyMatches.Profiles.Application.Dtos;

/// <summary>
/// Анкета другого пользователя для страницы знакомства.
/// </summary>
public record PublicProfileDto
{
    public Guid Id { get; init; }

    public Guid UserId { get; init; }

    public string Name { get; init; } = string.Empty;

    public int? Age { get; init; }

    public string Bio { get; init; } = string.Empty;

    public string Gender { get; init; } = string.Empty;

    public string Interests { get; init; } = string.Empty;

    public string LookingFor { get; init; } = string.Empty;

    public string ResidenceCity { get; init; } = string.Empty;

    public string BirthCity { get; init; } = string.Empty;
}
