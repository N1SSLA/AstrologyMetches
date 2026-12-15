using AstrologyMatches.Astrology.Application.Contracts;
using AstrologyMatches.Matching.Application.Services;
using AstrologyMatches.Matching.Domain;
using AstrologyMatches.Matching.Infrastructure.Persistence;
using AstrologyMatches.Notifications.Application.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Match = AstrologyMatches.Matching.Domain.Match;

namespace AstrologyMatches.Matching.Tests;

public class DateRecommendationServiceTests
{
    private readonly DateOnly _today = new(2026, 12, 15);
    private readonly MatchingDbContext _dbContext;
    private readonly Mock<IAstrologyModuleApi> _astrologyApi = new();
    private readonly Mock<INotificationsModuleApi> _notificationsApi = new();
    private readonly DateRecommendationService _service;

    public DateRecommendationServiceTests()
    {
        var options = new DbContextOptionsBuilder<MatchingDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _dbContext = new MatchingDbContext(options);

        // По умолчанию хороших дней нет; тесты сами задают рекомендации для нужных пар
        _astrologyApi
            .Setup(api => api.GetDateRecommendationsAsync(
                It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<DateOnly>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<DateRecommendationContract>());

        _service = new DateRecommendationService(
            _dbContext,
            _astrologyApi.Object,
            _notificationsApi.Object,
            NullLogger<DateRecommendationService>.Instance);
    }

    [Fact]
    public async Task SendRecommendationsAsync_GoodDays_NotifiesBothAboutBestDay()
    {
        Match match = await AddMatchAsync();
        SetupRecommendations(match, new[]
        {
            new DateRecommendationContract(new DateOnly(2026, 12, 17), 70, "Луна в тригоне"),
            new DateRecommendationContract(new DateOnly(2026, 12, 18), 90, "Венера в трине к Луне обоих")
        });

        await _service.SendRecommendationsAsync(_today, CancellationToken.None);

        VerifyNotified(match.UserAId, match.UserBId, match.Id);
        VerifyNotified(match.UserBId, match.UserAId, match.Id);
        _notificationsApi.Verify(api => api.CreateAsync(It.IsAny<CreateNotificationRequest>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
        _astrologyApi.Verify(api => api.GetDateRecommendationsAsync(
            match.UserAId, match.UserBId, _today, DateRecommendationService.DaysAhead, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SendRecommendationsAsync_NoGoodDays_SendsNothing()
    {
        await AddMatchAsync();

        await _service.SendRecommendationsAsync(_today, CancellationToken.None);

        _notificationsApi.Verify(api => api.CreateAsync(It.IsAny<CreateNotificationRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SendRecommendationsAsync_AstrologyFailsForOnePair_OtherPairsStillNotified()
    {
        Match failing = await AddMatchAsync();
        Match working = await AddMatchAsync();
        _astrologyApi
            .Setup(api => api.GetDateRecommendationsAsync(
                failing.UserAId, failing.UserBId, It.IsAny<DateOnly>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("AstroService недоступен"));
        SetupRecommendations(working, new[] { new DateRecommendationContract(new DateOnly(2026, 12, 18), 90, "Хорошо") });

        await _service.SendRecommendationsAsync(_today, CancellationToken.None);

        VerifyNotified(working.UserAId, working.UserBId, working.Id);
        _notificationsApi.Verify(api => api.CreateAsync(
            It.Is<CreateNotificationRequest>(r => r.MatchId == failing.Id), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SendRecommendationsAsync_MoreMatchesThanBatch_ChecksEveryMatch()
    {
        int matchCount = DateRecommendationService.BatchSize + 5;
        for (int i = 0; i < matchCount; i++)
        {
            await AddMatchAsync();
        }

        await _service.SendRecommendationsAsync(_today, CancellationToken.None);

        _astrologyApi.Verify(api => api.GetDateRecommendationsAsync(
            It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<DateOnly>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Exactly(matchCount));
    }

    [Fact]
    public async Task SendRecommendationsAsync_UnmatchedPair_Skipped()
    {
        Match match = await AddMatchAsync();
        SetupRecommendations(match, new[] { new DateRecommendationContract(new DateOnly(2026, 12, 18), 90, "Хорошо") });
        match.Unmatch(match.UserAId);
        await _dbContext.SaveChangesAsync();

        await _service.SendRecommendationsAsync(_today, CancellationToken.None);

        _astrologyApi.Verify(api => api.GetDateRecommendationsAsync(
            match.UserAId, match.UserBId, It.IsAny<DateOnly>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        _notificationsApi.Verify(api => api.CreateAsync(It.IsAny<CreateNotificationRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private async Task<Match> AddMatchAsync()
    {
        var match = new Match(Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow);
        _dbContext.Matches.Add(match);
        await _dbContext.SaveChangesAsync();
        return match;
    }

    private void SetupRecommendations(Match match, IReadOnlyList<DateRecommendationContract> recommendations)
    {
        _astrologyApi
            .Setup(api => api.GetDateRecommendationsAsync(
                match.UserAId, match.UserBId, It.IsAny<DateOnly>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(recommendations);
    }

    private void VerifyNotified(Guid recipientId, Guid partnerId, Guid matchId)
    {
        _notificationsApi.Verify(api => api.CreateAsync(
            It.Is<CreateNotificationRequest>(r =>
                r.RecipientId == recipientId
                && r.ActorId == partnerId
                && r.MatchId == matchId
                && r.Kind == NotificationKind.DateRecommendation
                && r.SkipIfUnreadExists
                && r.Body.Contains("18.12.2026")),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}
