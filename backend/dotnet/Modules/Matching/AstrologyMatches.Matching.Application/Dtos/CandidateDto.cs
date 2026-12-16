using AstrologyMatches.Astrology.Application.Dtos;

namespace AstrologyMatches.Matching.Application.Dtos;

/// <summary>
/// Карточка кандидата в ленте с рассчитанной совместимостью.
/// </summary>
public record CandidateDto
{
    public Guid UserId { get; init; }

    public Guid ProfileId { get; init; }

    public string Name { get; init; } = string.Empty;

    public int? Age { get; init; }

    public string? City { get; init; }

    /// <summary>
    /// Русское название солнечного знака, например «Лев».
    /// </summary>
    public string ZodiacSign { get; init; } = string.Empty;

    public string? MainPhotoUrl { get; init; }

    /// <summary>
    /// Все фото кандидата: сначала главное, затем остальные.
    /// </summary>
    public IReadOnlyList<string> PhotoUrls { get; init; } = Array.Empty<string>();

    public int MatchPercent { get; init; }

    public string ScoreDescription { get; init; } = string.Empty;

    public IReadOnlyList<CompatibilityAspectDto> Aspects { get; init; } = Array.Empty<CompatibilityAspectDto>();
}
