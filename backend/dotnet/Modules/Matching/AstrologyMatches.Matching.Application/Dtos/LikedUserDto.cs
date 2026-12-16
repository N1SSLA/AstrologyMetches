namespace AstrologyMatches.Matching.Application.Dtos;

/// <summary>
/// Пользователь, которому текущий пользователь поставил лайк.
/// </summary>
public record LikedUserDto
{
    public Guid UserId { get; init; }

    public Guid? ProfileId { get; init; }

    public string Name { get; init; } = string.Empty;

    public int? Age { get; init; }

    public string ZodiacSign { get; init; } = string.Empty;

    public string? City { get; init; }

    public string? MainPhotoUrl { get; init; }

    public DateTime LikedAt { get; init; }
}
