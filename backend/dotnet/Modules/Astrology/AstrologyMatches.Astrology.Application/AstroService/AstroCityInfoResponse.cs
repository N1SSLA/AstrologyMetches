using System.Text.Json.Serialization;

namespace AstrologyMatches.Astrology.Application.AstroService;

/// <summary>
/// Ответ AstroService на поиск координат и часового пояса города.
/// </summary>
public record AstroCityInfoResponse
{
    [JsonPropertyName("city")]
    public string City { get; init; } = string.Empty;

    [JsonPropertyName("lat")]
    public double Lat { get; init; }

    [JsonPropertyName("lng")]
    public double Lng { get; init; }

    [JsonPropertyName("timezone")]
    public string TimeZone { get; init; } = string.Empty;
}
