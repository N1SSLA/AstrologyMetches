namespace AstrologyMatches.Astrology.Application.Dtos;

/// <summary>
/// Совместимость текущего пользователя с другим пользователем.
/// </summary>
public record CompatibilityDto
{
    public Guid UserAId { get; init; }

    public Guid UserBId { get; init; }

    public int MatchPercent { get; init; }

    public string ScoreDescription { get; init; } = string.Empty;

    public DateTime CalculatedAt { get; init; }

    public IReadOnlyList<CompatibilityAspectDto> Aspects { get; init; } = Array.Empty<CompatibilityAspectDto>();
}
