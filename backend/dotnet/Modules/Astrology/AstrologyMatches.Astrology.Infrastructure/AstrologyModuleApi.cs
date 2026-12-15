using AstrologyMatches.Astrology.Application;
using AstrologyMatches.Astrology.Application.Contracts;
using AstrologyMatches.Astrology.Application.Dtos;
using AstrologyMatches.Astrology.Application.Services;
using Microsoft.EntityFrameworkCore;

namespace AstrologyMatches.Astrology.Infrastructure;

/// <summary>
/// Реализация публичного API модуля Astrology для других модулей.
/// </summary>
public class AstrologyModuleApi : IAstrologyModuleApi
{
    private readonly IAstrologyService _astrologyService;
    private readonly IAstrologyDbContext _dbContext;

    public AstrologyModuleApi(IAstrologyService astrologyService, IAstrologyDbContext dbContext)
    {
        _astrologyService = astrologyService;
        _dbContext = dbContext;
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

    public async Task<IReadOnlyDictionary<Guid, SavedCompatibilityContract>> GetSavedCompatibilitiesAsync(
        Guid userId,
        IReadOnlyCollection<Guid> partnerUserIds,
        CancellationToken cancellationToken)
    {
        // Отчёт хранится один на пару, а пользователь может быть в нём и первым, и вторым
        var savedScores = await _dbContext.CompatibilityReports
            .AsNoTracking()
            .Where(r => (r.UserAId == userId && partnerUserIds.Contains(r.UserBId))
                || (r.UserBId == userId && partnerUserIds.Contains(r.UserAId)))
            .Where(r => r.Score != null)
            .Select(r => new
            {
                PartnerUserId = r.UserAId == userId ? r.UserBId : r.UserAId,
                MatchPercent = r.Score!.MatchPercent,
                Description = r.Score!.Description
            })
            .ToListAsync(cancellationToken);

        return savedScores.ToDictionary(
            s => s.PartnerUserId,
            s => new SavedCompatibilityContract(s.MatchPercent, s.Description));
    }
}
