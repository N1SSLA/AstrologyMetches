using AstrologyMatches.Astrology.Application;
using AstrologyMatches.Astrology.Application.Contracts;
using AstrologyMatches.Astrology.Application.Dtos;
using AstrologyMatches.Astrology.Domain;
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
        if (partnerUserIds.Count == 0)
        {
            return new Dictionary<Guid, SavedCompatibilityContract>();
        }

        // Отчёт хранится один на пару, а пользователь может быть в нём и первым, и вторым
        List<CompatibilityReport> reports = await _dbContext.CompatibilityReports
            .AsNoTracking()
            .Include(r => r.Score)
            .Include(r => r.Aspects)
            .Where(r => (r.UserAId == userId && partnerUserIds.Contains(r.UserBId))
                || (r.UserBId == userId && partnerUserIds.Contains(r.UserAId)))
            .Where(r => r.Score != null)
            .ToListAsync(cancellationToken);

        if (reports.Count == 0)
        {
            return new Dictionary<Guid, SavedCompatibilityContract>();
        }

        // После изменения данных рождения фронт пересчитывает натальную карту,
        // поэтому отчёт старше карты любого из партнёров считаем устаревшим
        List<Guid> userIds = partnerUserIds.Append(userId).Distinct().ToList();
        Dictionary<Guid, DateTime> chartCalculatedAt = await _dbContext.NatalCharts
            .AsNoTracking()
            .Where(chart => userIds.Contains(chart.UserId))
            .ToDictionaryAsync(chart => chart.UserId, chart => chart.CalculatedAt, cancellationToken);

        var result = new Dictionary<Guid, SavedCompatibilityContract>();
        foreach (CompatibilityReport report in reports)
        {
            bool isStale = IsStale(report.UserAId, report.CalculatedAt, chartCalculatedAt)
                || IsStale(report.UserBId, report.CalculatedAt, chartCalculatedAt);
            if (isStale)
            {
                continue;
            }

            Guid partnerUserId = report.UserAId == userId ? report.UserBId : report.UserAId;
            result[partnerUserId] = new SavedCompatibilityContract(
                report.Score!.MatchPercent,
                report.Score.Description)
            {
                Aspects = report.Aspects
                    .OrderBy(aspect => aspect.Position)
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

        return result;
    }

    private static bool IsStale(
        Guid userId,
        DateTime calculatedAt,
        IReadOnlyDictionary<Guid, DateTime> chartCalculatedAt)
    {
        return chartCalculatedAt.TryGetValue(userId, out DateTime chartTime)
            && chartTime > calculatedAt;
    }
}
