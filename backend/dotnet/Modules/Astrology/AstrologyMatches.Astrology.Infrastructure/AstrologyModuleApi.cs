using AstrologyMatches.Astrology.Application.Contracts;
using AstrologyMatches.Astrology.Application.Dtos;
using AstrologyMatches.Astrology.Application.Services;

namespace AstrologyMatches.Astrology.Infrastructure;

/// <summary>
/// Реализация публичного API модуля Astrology для других модулей.
/// </summary>
public class AstrologyModuleApi : IAstrologyModuleApi
{
    private readonly IAstrologyService _astrologyService;

    public AstrologyModuleApi(IAstrologyService astrologyService)
    {
        _astrologyService = astrologyService;
    }

    public async Task<CompatibilityContract> GetCompatibilityAsync(
        Guid userAId,
        Guid userBId,
        CancellationToken cancellationToken)
    {
        CompatibilityDto compatibility = await _astrologyService.GetCompatibilityAsync(
            userAId,
            userBId,
            cancellationToken);

        return new CompatibilityContract
        {
            UserAId = compatibility.UserAId,
            UserBId = compatibility.UserBId,
            MatchPercent = compatibility.MatchPercent,
            ScoreDescription = compatibility.ScoreDescription,
            CalculatedAt = compatibility.CalculatedAt,
            Aspects = compatibility.Aspects
                .Select(aspect => new CompatibilityAspectContract
                {
                    Title = aspect.Title,
                    Description = aspect.Description,
                    IsHarmonious = aspect.IsHarmonious,
                    IsPassionSpark = aspect.IsPassionSpark,
                    Orb = aspect.Orb
                })
                .ToList()
        };
    }

    public Task<IReadOnlyList<DateRecommendationContract>> GetDateRecommendationsAsync(
        Guid userAId,
        Guid userBId,
        DateOnly fromDate,
        int days,
        CancellationToken cancellationToken)
    {
        // Расчёт делает AstroService (ASVC-5), но формат его эндпоинта ещё не согласован с владельцем сервиса.
        // Пока возвращаем «хороших дней нет», чтобы рассылка работала и ничего не отправляла.
        // Когда контракт появится: метод в IAstroServiceClient + вызов здесь через данные рождения обоих
        IReadOnlyList<DateRecommendationContract> noRecommendations = Array.Empty<DateRecommendationContract>();
        return Task.FromResult(noRecommendations);
    }
}
