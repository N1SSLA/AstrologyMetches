namespace AstrologyMatches.Astrology.Application.AstroService;

/// <summary>
/// Клиент микросервиса AstroService. Реализуется в Infrastructure.
/// </summary>
public interface IAstroServiceClient
{
    /// <summary>
    /// Просит AstroService рассчитать знаки планет и баланс стихий.
    /// </summary>
    Task<AstroProfileResponse> GetProfileAsync(AstroBirthData birthData, CancellationToken cancellationToken);

    /// <summary>
    /// Просит AstroService нарисовать SVG натальной карты.
    /// </summary>
    Task<byte[]> GetChartSvgAsync(AstroBirthData birthData, CancellationToken cancellationToken);

    /// <summary>
    /// Просит AstroService найти координаты и часовой пояс города.
    /// </summary>
    Task<AstroCityInfoResponse> GetCityInfoAsync(string city, CancellationToken cancellationToken);

    /// <summary>
    /// Просит AstroService рассчитать совместимость двух людей.
    /// </summary>
    Task<AstroCompatibilityResponse> GetCompatibilityAsync(
        AstroBirthData userA,
        AstroBirthData userB,
        CancellationToken cancellationToken);
}
