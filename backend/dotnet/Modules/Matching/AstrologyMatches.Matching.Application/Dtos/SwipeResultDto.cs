namespace AstrologyMatches.Matching.Application.Dtos;

/// <summary>
/// Результат свайпа: случился ли мэтч.
/// </summary>
public record SwipeResultDto
{
    public bool IsMatch { get; init; }

    public MatchDto? Match { get; init; }
}
