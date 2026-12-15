using System.Text.Json.Serialization;

namespace AstrologyMatches.Astrology.Application.AstroService;

/// <summary>
/// Запрос в AstroService на расчёт совместимости двух людей.
/// </summary>
public record AstroCompatibilityRequest
{
    [JsonPropertyName("user_a")]
    public AstroBirthData UserA { get; init; } = new();

    [JsonPropertyName("user_b")]
    public AstroBirthData UserB { get; init; } = new();
}
