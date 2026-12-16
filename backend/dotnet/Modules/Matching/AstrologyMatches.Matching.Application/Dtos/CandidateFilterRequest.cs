using System.ComponentModel.DataAnnotations;

namespace AstrologyMatches.Matching.Application.Dtos;

/// <summary>
/// Фильтры ленты кандидатов. Пустые поля не ограничивают выборку.
/// </summary>
public record CandidateFilterRequest
{
    /// <summary>
    /// Сколько подходящих кандидатов пропустить перед порцией.
    /// </summary>
    [Range(0, int.MaxValue, ErrorMessage = "Смещение не может быть отрицательным.")]
    public int Offset { get; init; }

    /// <summary>
    /// Размер порции кандидатов.
    /// </summary>
    [Range(1, 20, ErrorMessage = "Размер порции должен быть от 1 до 20.")]
    public int Limit { get; init; } = 12;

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
