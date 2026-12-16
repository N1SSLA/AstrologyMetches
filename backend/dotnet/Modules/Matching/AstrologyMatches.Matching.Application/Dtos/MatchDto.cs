using AstrologyMatches.Astrology.Application.Dtos;

namespace AstrologyMatches.Matching.Application.Dtos;

/// <summary>
/// Мэтч текущего пользователя с другим пользователем.
/// </summary>
public record MatchDto
{
    public Guid MatchId { get; init; }

    public Guid UserId { get; init; }

    public Guid? ProfileId { get; init; }

    public string Name { get; init; } = string.Empty;

    public int? Age { get; init; }

    public string? City { get; init; }

    public string? MainPhotoUrl { get; init; }

    /// <summary>
    /// Совместимость пары 0–100. null, если её ещё не считали (обычно считается в момент мэтча).
    /// </summary>
    public int? MatchPercent { get; init; }

    public string ScoreDescription { get; init; } = string.Empty;

    public DateTime MatchedAt { get; init; }
}
