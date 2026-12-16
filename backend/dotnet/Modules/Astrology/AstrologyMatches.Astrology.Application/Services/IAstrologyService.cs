using AstrologyMatches.Astrology.Application.Dtos;

namespace AstrologyMatches.Astrology.Application.Services;

/// <summary>
/// Натальная карта текущего пользователя.
/// </summary>
public interface IAstrologyService
{
    /// <summary>
    /// Пересчитывает карту по данным рождения пользователя и возвращает её.
    /// </summary>
    Task<NatalProfileDto> GetMyNatalProfileAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Возвращает SVG натальной карты пользователя.
    /// </summary>
    Task<byte[]> GetMyChartSvgAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Возвращает координаты и часовой пояс города для формы профиля.
    /// </summary>
    Task<CityInfoDto> GetCityInfoAsync(string city, CancellationToken cancellationToken);

    /// <summary>
    /// Считает и сохраняет совместимость двух пользователей.
    /// </summary>
    Task<CompatibilityDto> GetCompatibilityAsync(Guid userAId, Guid userBId, CancellationToken cancellationToken);
}
