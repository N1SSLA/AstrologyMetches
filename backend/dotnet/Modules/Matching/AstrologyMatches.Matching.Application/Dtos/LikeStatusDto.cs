namespace AstrologyMatches.Matching.Application.Dtos;

/// <summary>
/// Поставил ли текущий пользователь лайк другому пользователю.
/// </summary>
public record LikeStatusDto
{
    public Guid TargetUserId { get; init; }

    public bool IsLiked { get; init; }
}
