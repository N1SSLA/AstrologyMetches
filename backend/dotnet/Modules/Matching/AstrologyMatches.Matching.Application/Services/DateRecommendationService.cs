using AstrologyMatches.Astrology.Application.Contracts;
using AstrologyMatches.Matching.Domain;
using AstrologyMatches.Notifications.Application.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AstrologyMatches.Matching.Application.Services;

public class DateRecommendationService : IDateRecommendationService
{
    public const int DaysAhead = 7;
    public const int BatchSize = 100;

    private const string Title = "Хороший день для свидания";
    private const int MaxReasonLength = 300;

    private readonly IMatchingDbContext _dbContext;
    private readonly IAstrologyModuleApi _astrologyApi;
    private readonly INotificationsModuleApi _notificationsApi;
    private readonly ILogger<DateRecommendationService> _logger;

    public DateRecommendationService(
        IMatchingDbContext dbContext,
        IAstrologyModuleApi astrologyApi,
        INotificationsModuleApi notificationsApi,
        ILogger<DateRecommendationService> logger)
    {
        _dbContext = dbContext;
        _astrologyApi = astrologyApi;
        _notificationsApi = notificationsApi;
        _logger = logger;
    }

    public async Task SendRecommendationsAsync(DateOnly today, CancellationToken cancellationToken)
    {
        int sentCount = 0;
        int skip = 0;

        while (true)
        {
            // Мэтчей может быть много, поэтому идём пачками, а не грузим всю таблицу сразу.
            // Размэтча пока нет (MATCH-5), поэтому берём все мэтчи; когда появится статус — фильтровать по активным
            List<Match> matches = await _dbContext.Matches
                .AsNoTracking()
                .OrderBy(m => m.CreatedAt)
                .ThenBy(m => m.Id)
                .Skip(skip)
                .Take(BatchSize)
                .ToListAsync(cancellationToken);

            if (matches.Count == 0)
            {
                break;
            }

            foreach (Match match in matches)
            {
                bool sent = await SendForMatchAsync(match, today, cancellationToken);
                if (sent)
                {
                    sentCount++;
                }
            }

            skip += BatchSize;
        }

        _logger.LogInformation("Рекомендации дней для свидания на {Today} отправлены {Count} парам", today, sentCount);
    }

    private async Task<bool> SendForMatchAsync(Match match, DateOnly today, CancellationToken cancellationToken)
    {
        IReadOnlyList<DateRecommendationContract> recommendations;
        try
        {
            recommendations = await _astrologyApi.GetDateRecommendationsAsync(
                match.UserAId, match.UserBId, today, DaysAhead, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Ошибка одной пары (нет данных рождения, AstroService не ответил) не должна останавливать рассылку остальным
            _logger.LogWarning(exception, "Не удалось получить рекомендации дней для мэтча {MatchId}", match.Id);
            return false;
        }

        if (recommendations.Count == 0)
        {
            return false;
        }

        DateRecommendationContract bestDay = recommendations
            .OrderByDescending(r => r.Score)
            .First();
        string body = BuildBody(bestDay);

        await NotifyAsync(match.UserAId, match.UserBId, match.Id, body, cancellationToken);
        await NotifyAsync(match.UserBId, match.UserAId, match.Id, body, cancellationToken);
        return true;
    }

    private Task NotifyAsync(Guid recipientId, Guid partnerId, Guid matchId, string body, CancellationToken cancellationToken)
    {
        // SkipIfUnreadExists: если прошлую рекомендацию по этой паре ещё не прочитали, новую не шлём
        return _notificationsApi.CreateAsync(
            new CreateNotificationRequest(
                recipientId,
                NotificationKind.DateRecommendation,
                Title,
                body,
                ActorId: partnerId,
                MatchId: matchId,
                SkipIfUnreadExists: true),
            cancellationToken);
    }

    private static string BuildBody(DateRecommendationContract bestDay)
    {
        string reason = bestDay.Reason.Length <= MaxReasonLength
            ? bestDay.Reason
            : bestDay.Reason[..MaxReasonLength] + "…";

        return $"{bestDay.Date:dd.MM.yyyy} — благоприятный день для встречи. {reason}".Trim();
    }
}
