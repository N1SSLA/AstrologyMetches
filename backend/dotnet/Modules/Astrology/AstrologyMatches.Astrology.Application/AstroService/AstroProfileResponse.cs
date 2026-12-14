using System.Text.Json.Serialization;

namespace AstrologyMatches.Astrology.Application.AstroService;

/// <summary>
/// Ответ AstroService на расчёт профиля.
/// </summary>
public record AstroProfileResponse
{
    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    [JsonPropertyName("city")]
    public string City { get; init; } = string.Empty;

    [JsonPropertyName("has_birth_time")]
    public bool HasBirthTime { get; init; }

    [JsonPropertyName("elements_percent")]
    public AstroElementsResponse ElementsPercent { get; init; } = new();

    [JsonPropertyName("core_planets")]
    public AstroCorePlanetsResponse CorePlanets { get; init; } = new();
}

public record AstroElementsResponse
{
    [JsonPropertyName("fire")]
    public int Fire { get; init; }

    [JsonPropertyName("earth")]
    public int Earth { get; init; }

    [JsonPropertyName("air")]
    public int Air { get; init; }

    [JsonPropertyName("water")]
    public int Water { get; init; }
}

public record AstroCorePlanetsResponse
{
    [JsonPropertyName("sun")]
    public AstroPlanetResponse? Sun { get; init; }

    [JsonPropertyName("moon")]
    public AstroPlanetResponse? Moon { get; init; }

    [JsonPropertyName("ascendant")]
    public AstroPlanetResponse? Ascendant { get; init; }

    [JsonPropertyName("venus")]
    public AstroPlanetResponse? Venus { get; init; }

    [JsonPropertyName("mars")]
    public AstroPlanetResponse? Mars { get; init; }
}

public record AstroPlanetResponse
{
    [JsonPropertyName("sign")]
    public string Sign { get; init; } = string.Empty;

    [JsonPropertyName("element")]
    public string Element { get; init; } = string.Empty;
}
