namespace AstrologyMatches.Profiles.Application.Contracts;

/// <summary>
/// Карточка кандидата для ленты знакомств.
/// </summary>
public record CandidateCardContract
{
    public Guid UserId { get; init; }

    /// <summary>
    /// Id анкеты: нужен фронту для api/profiles/{profileId}/...
    /// </summary>
    public Guid ProfileId { get; init; }

    public string Name { get; init; } = string.Empty;

    public int? Age { get; init; }

    /// <summary>
    /// Город проживания, а если он не указан — город рождения.
    /// </summary>
    public string? City { get; init; }

    public string ResidenceCity { get; init; } = string.Empty;

    public string Gender { get; init; } = string.Empty;

    public string LookingFor { get; init; } = string.Empty;

    public string Interests { get; init; } = string.Empty;

    public DateOnly? DateOfBirth { get; init; }

    public bool HasBirthTime { get; init; }

    public string? MainPhotoUrl { get; init; }

    /// <summary>
    /// Все фото кандидата: сначала главное, затем остальные в порядке позиции.
    /// </summary>
    public IReadOnlyList<string> PhotoUrls { get; init; } = Array.Empty<string>();
}
