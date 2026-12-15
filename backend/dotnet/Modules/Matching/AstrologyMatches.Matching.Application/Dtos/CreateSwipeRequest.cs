using System.ComponentModel.DataAnnotations;

namespace AstrologyMatches.Matching.Application.Dtos;

/// <summary>
/// Свайп по анкете кандидата.
/// </summary>
public record CreateSwipeRequest
{
    [Required]
    public Guid TargetUserId { get; init; }

    /// <summary>
    /// Решение: like или pass.
    /// </summary>
    [Required]
    [StringLength(10)]
    public string Decision { get; init; } = string.Empty;
}
