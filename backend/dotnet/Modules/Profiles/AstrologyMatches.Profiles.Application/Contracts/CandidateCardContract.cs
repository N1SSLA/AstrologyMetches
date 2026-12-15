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

    public string? City { get; init; }

    public bool HasBirthTime { get; init; }

    public string? MainPhotoUrl { get; init; }
}
