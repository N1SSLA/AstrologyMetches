using AstrologyMatches.Matching.Application.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AstrologyMatches.Matching.Infrastructure.BackgroundJobs;

/// <summary>
/// Раз в сутки (после 09:00 UTC) рассылает парам с мэтчем рекомендации дней для свидания.
/// Сама логика — в <see cref="IDateRecommendationService"/>, здесь только расписание.
/// </summary>
public class DateRecommendationJob : BackgroundService
{
    public const int RunHourUtc = 9;

    private static readonly TimeSpan CheckInterval = TimeSpan.FromHours(1);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<DateRecommendationJob> _logger;

    // Дата последнего запуска хранится в памяти: после перезапуска API рассылка может пройти ещё раз в тот же день,
    // но повторов не будет, пока прошлая рекомендация не прочитана (SkipIfUnreadExists)
    private DateOnly? _lastRunDate;

    public DateRecommendationJob(IServiceScopeFactory scopeFactory, ILogger<DateRecommendationJob> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    /// <summary>
    /// Пора ли запускать рассылку: уже наступило время запуска и сегодня её ещё не было.
    /// </summary>
    public static bool ShouldRun(DateTime nowUtc, DateOnly? lastRunDate)
    {
        DateOnly today = DateOnly.FromDateTime(nowUtc);
        return nowUtc.Hour >= RunHourUtc && lastRunDate != today;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(CheckInterval);

        // Первая проверка сразу при старте, дальше — раз в час
        do
        {
            DateTime nowUtc = DateTime.UtcNow;
            if (ShouldRun(nowUtc, _lastRunDate))
            {
                await RunOnceAsync(DateOnly.FromDateTime(nowUtc), stoppingToken);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task RunOnceAsync(DateOnly today, CancellationToken stoppingToken)
    {
        try
        {
            // BackgroundService живёт всё время работы приложения (singleton), а сервисы с DbContext — Scoped.
            // Поэтому на каждый запуск создаём свой scope
            using IServiceScope scope = _scopeFactory.CreateScope();
            var service = scope.ServiceProvider.GetRequiredService<IDateRecommendationService>();
            await service.SendRecommendationsAsync(today, stoppingToken);

            _lastRunDate = today;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Необработанное исключение в BackgroundService останавливает всё приложение,
            // поэтому пишем в лог и пробуем снова на следующей проверке
            _logger.LogError(exception, "Рассылка рекомендаций дней для свидания на {Today} не удалась", today);
        }
    }
}
