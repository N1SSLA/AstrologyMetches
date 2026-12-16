using System.ComponentModel.DataAnnotations;

namespace AstrologyMatches.Matching.Application.Dtos;

/// <summary>
/// Фильтры ленты кандидатов. Пустые поля не ограничивают выборку.
/// </summary>
public record CandidateFilterRequest
{
    [Range(18, 100, ErrorMessage = "Минимальный возраст должен быть от 18 до 100.")]
    public int? MinAge { get; init; }

    [Range(18, 100, ErrorMessage = "Максимальный возраст должен быть от 18 до 100.")]
    public int? MaxAge { get; init; }

    public string? Gender { get; init; }

    public string? LookingFor { get; init; }

    /// <summary>
    /// Коды знаков зодиака, например Leo. Кандидат подходит, если его знак есть в списке.
    /// </summary>
    public List<string> ZodiacSigns { get; init; } = new();

    public List<string> Interests { get; init; } = new();
}
