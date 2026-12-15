using System.Text.Json.Serialization;

namespace AstrologyMatches.Astrology.Application.AstroService;

/// <summary>
/// Ответ AstroService на расчёт совместимости.
/// </summary>
public record AstroCompatibilityResponse
{
    [JsonPropertyName("user_a")]
    public string UserA { get; init; } = string.Empty;

    [JsonPropertyName("user_b")]
    public string UserB { get; init; } = string.Empty;

    [JsonPropertyName("match_percent")]
    public int MatchPercent { get; init; }

    [JsonPropertyName("score_description")]
    public string ScoreDescription { get; init; } = string.Empty;

    [JsonPropertyName("core_aspects")]
    public List<AstroAspectResponse> CoreAspects { get; init; } = new();
}

public record AstroAspectResponse
{
    [JsonPropertyName("title")]
    public string Title { get; init; } = string.Empty;

    [JsonPropertyName("description")]
    public string Description { get; init; } = string.Empty;

    [JsonPropertyName("is_harmonious")]
    public bool IsHarmonious { get; init; }

    [JsonPropertyName("is_passion_spark")]
    public bool IsPassionSpark { get; init; }

    [JsonPropertyName("orb")]
    public double Orb { get; init; }
}
