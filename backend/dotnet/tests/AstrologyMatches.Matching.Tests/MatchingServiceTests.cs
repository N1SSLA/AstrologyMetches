using AstrologyMatches.Astrology.Application.Contracts;
using AstrologyMatches.Matching.Application.Dtos;
using AstrologyMatches.Matching.Application.Services;
using AstrologyMatches.Matching.Domain;
using AstrologyMatches.Matching.Infrastructure.Persistence;
using AstrologyMatches.Notifications.Application.Contracts;
using AstrologyMatches.Profiles.Application.Contracts;
using AstrologyMatches.Shared.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace AstrologyMatches.Matching.Tests;

public class MatchingServiceTests
{
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _targetUserId = Guid.NewGuid();
    private readonly MatchingDbContext _dbContext;
    private readonly Mock<IProfilesModuleApi> _profilesApi = new();
    private readonly Mock<IAstrologyModuleApi> _astrologyApi = new();
    private readonly Mock<INotificationsModuleApi> _notificationsApi = new();
    private readonly MatchingService _service;

    public MatchingServiceTests()
    {
        var options = new DbContextOptionsBuilder<MatchingDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _dbContext = new MatchingDbContext(options);

        _profilesApi
            .Setup(api => api.UserHasProfileAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _profilesApi
            .Setup(api => api.GetBirthDataAsync(_targetUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BirthDataContract
            {
                Name = "Анна",
                DateOfBirth = new DateOnly(1998, 3, 14),
                City = "Москва",
                TimeZone = "Europe/Moscow"
            });
        _profilesApi
            .Setup(api => api.GetCandidateCardsAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<CandidateCardContract>
            {
                new()
                {
                    UserId = _targetUserId,
                    Name = "Анна",
                    Age = 27,
                    City = "Москва"
                }
            });
        _astrologyApi
            .Setup(api => api.GetCompatibilityAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CompatibilityContract
            {
                MatchPercent = 88,
                ScoreDescription = "Отличная пара"
            });

        _astrologyApi
            .Setup(api => api.GetSavedCompatibilitiesAsync(
                _userId,
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, SavedCompatibilityContract>
            {
                [_targetUserId] = new SavedCompatibilityContract(91, "Сохранённая оценка")
            });

        _service = new MatchingService(
            _dbContext,
            _profilesApi.Object,
            _astrologyApi.Object,
            _notificationsApi.Object,
            NullLogger<MatchingService>.Instance);
    }

    [Fact]
    public async Task SwipeAsync_MutualLike_CreatesMatch()
    {
        _dbContext.Swipes.Add(new Swipe(_targetUserId, _userId, SwipeDecision.Like, DateTime.UtcNow));
        await _dbContext.SaveChangesAsync(CancellationToken.None);

        SwipeResultDto result = await _service.SwipeAsync(
            _userId,
            new CreateSwipeRequest { TargetUserId = _targetUserId, Decision = "like" },
            CancellationToken.None);

        Assert.True(result.IsMatch);
        Assert.NotNull(result.Match);
        Assert.Equal(88, result.Match!.MatchPercent);
        Assert.Equal(1, await _dbContext.Matches.CountAsync());
    }

    [Fact]
    public async Task SwipeAsync_Pass_DoesNotCreateMatch()
    {
        SwipeResultDto result = await _service.SwipeAsync(
            _userId,
            new CreateSwipeRequest { TargetUserId = _targetUserId, Decision = "pass" },
            CancellationToken.None);

        Assert.False(result.IsMatch);
        Assert.Equal(0, await _dbContext.Matches.CountAsync());
    }

    [Fact]
    public async Task SwipeAsync_LikeWithoutReciprocalLike_CreatesNewLikeNotification()
    {
        SwipeResultDto result = await _service.SwipeAsync(
            _userId,
            new CreateSwipeRequest { TargetUserId = _targetUserId, Decision = "like" },
            CancellationToken.None);

        Assert.False(result.IsMatch);
        _notificationsApi.Verify(api => api.CreateAsync(
            It.Is<CreateNotificationRequest>(request =>
                request.RecipientId == _targetUserId
                && request.Kind == NotificationKind.NewLike
                && request.ActorId == _userId
                && request.MatchId == null),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SwipeAsync_MutualLike_CreatesNewMatchNotificationsForBothUsers()
    {
        _dbContext.Swipes.Add(new Swipe(_targetUserId, _userId, SwipeDecision.Like, DateTime.UtcNow));
        await _dbContext.SaveChangesAsync(CancellationToken.None);

        SwipeResultDto result = await _service.SwipeAsync(
            _userId,
            new CreateSwipeRequest { TargetUserId = _targetUserId, Decision = "like" },
            CancellationToken.None);

        Assert.True(result.IsMatch);
        _notificationsApi.Verify(api => api.CreateAsync(
            It.Is<CreateNotificationRequest>(request =>
                request.RecipientId == _targetUserId
                && request.Kind == NotificationKind.NewMatch
                && request.MatchId == result.Match!.MatchId),
            It.IsAny<CancellationToken>()), Times.Once);
        _notificationsApi.Verify(api => api.CreateAsync(
            It.Is<CreateNotificationRequest>(request =>
                request.RecipientId == _userId
                && request.Kind == NotificationKind.NewMatch
                && request.ActorId == _targetUserId
                && request.MatchId == result.Match!.MatchId),
            It.IsAny<CancellationToken>()), Times.Once);
        _notificationsApi.Verify(api => api.CreateAsync(
            It.Is<CreateNotificationRequest>(request => request.Kind == NotificationKind.NewLike),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetCandidatesAsync_AppliesAllFilters()
    {
        Guid expectedUserId = Guid.NewGuid();
        Guid expectedProfileId = Guid.NewGuid();
        _profilesApi
            .Setup(api => api.GetCandidateCardsAsync(
                _userId,
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<CandidateCardContract>
            {
                new()
                {
                    UserId = expectedUserId,
                    ProfileId = expectedProfileId,
                    Name = "Подходящая",
                    Age = 25,
                    Gender = "Женский",
                    LookingFor = "Отношения",
                    Interests = "Кофе, Кино",
                    DateOfBirth = new DateOnly(2000, 8, 1)
                },
                new()
                {
                    UserId = Guid.NewGuid(),
                    Name = "Другой знак",
                    Age = 25,
                    Gender = "Женский",
                    LookingFor = "Отношения",
                    Interests = "Кофе",
                    DateOfBirth = new DateOnly(2000, 7, 1)
                },
                new()
                {
                    UserId = Guid.NewGuid(),
                    Name = "Слишком взрослая",
                    Age = 35,
                    Gender = "Женский",
                    LookingFor = "Отношения",
                    Interests = "Кофе",
                    DateOfBirth = new DateOnly(1990, 8, 1)
                },
                new()
                {
                    UserId = Guid.NewGuid(),
                    Name = "Другой пол",
                    Age = 25,
                    Gender = "Мужской",
                    LookingFor = "Отношения",
                    Interests = "Кофе",
                    DateOfBirth = new DateOnly(2000, 8, 1)
                }
            });

        IReadOnlyList<CandidateDto> candidates = await _service.GetCandidatesAsync(
            _userId,
            new CandidateFilterRequest
            {
                MinAge = 20,
                MaxAge = 30,
                Gender = "Женский",
                LookingFor = "Отношения",
                ZodiacSign = "Leo",
                Interests = new List<string> { "Кофе" }
            },
            CancellationToken.None);

        CandidateDto candidate = Assert.Single(candidates);
        Assert.Equal(expectedUserId, candidate.UserId);
        Assert.Equal(expectedProfileId, candidate.ProfileId);
        Assert.Equal("Лев", candidate.ZodiacSign);
    }

    [Fact]
    public async Task GetCandidatesAsync_MinAgeGreaterThanMaxAge_ThrowsValidationException()
    {
        await Assert.ThrowsAsync<ValidationException>(() => _service.GetCandidatesAsync(
            _userId,
            new CandidateFilterRequest { MinAge = 30, MaxAge = 20 },
            CancellationToken.None));
    }

    [Fact]
    public async Task GetCandidatesAsync_UnknownZodiacSign_ThrowsValidationException()
    {
        await Assert.ThrowsAsync<ValidationException>(() => _service.GetCandidatesAsync(
            _userId,
            new CandidateFilterRequest { ZodiacSign = "Ophiuchus" },
            CancellationToken.None));
    }

    [Fact]
    public async Task GetMatchesAsync_ReturnsMatchWithCompatibility()
    {
        var firstId = _userId.CompareTo(_targetUserId) <= 0 ? _userId : _targetUserId;
        var secondId = _userId.CompareTo(_targetUserId) <= 0 ? _targetUserId : _userId;
        _dbContext.Matches.Add(new AstrologyMatches.Matching.Domain.Match(firstId, secondId, DateTime.UtcNow));
        await _dbContext.SaveChangesAsync(CancellationToken.None);

        IReadOnlyList<MatchDto> matches = await _service.GetMatchesAsync(_userId, CancellationToken.None);

        MatchDto match = Assert.Single(matches);
        Assert.Equal(_targetUserId, match.UserId);
        Assert.Equal("Анна", match.Name);
        Assert.Equal(91, match.MatchPercent);
        Assert.Equal("Сохранённая оценка", match.ScoreDescription);

        // Список не пересчитывает совместимость через AstroService
        _astrologyApi.Verify(api => api.GetCompatibilityAsync(
            It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetMatchesAsync_CompatibilityNotSaved_ReturnsMatchWithNullPercent()
    {
        await AddMatchWithTargetAsync();
        _astrologyApi
            .Setup(api => api.GetSavedCompatibilitiesAsync(
                _targetUserId,
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, SavedCompatibilityContract>());

        // Для этого пользователя сохранённой совместимости нет
        IReadOnlyList<MatchDto> matches = await _service.GetMatchesAsync(_targetUserId, CancellationToken.None);

        MatchDto match = Assert.Single(matches);
        Assert.Null(match.MatchPercent);
        Assert.Equal(string.Empty, match.ScoreDescription);
    }

    [Fact]
    public async Task UnmatchAsync_Participant_MatchDisappearsFromList()
    {
        AstrologyMatches.Matching.Domain.Match match = await AddMatchWithTargetAsync();

        await _service.UnmatchAsync(_userId, match.Id, CancellationToken.None);

        Assert.Equal(MatchStatus.Unmatched, match.Status);
        Assert.Empty(await _service.GetMatchesAsync(_userId, CancellationToken.None));
        Assert.Empty(await _service.GetMatchesAsync(_targetUserId, CancellationToken.None));
    }

    [Fact]
    public async Task UnmatchAsync_ForeignMatch_ThrowsNotFoundException()
    {
        AstrologyMatches.Matching.Domain.Match match = await AddMatchWithTargetAsync();

        await Assert.ThrowsAsync<NotFoundException>(
            () => _service.UnmatchAsync(Guid.NewGuid(), match.Id, CancellationToken.None));
        Assert.True(match.IsActive);
    }

    [Fact]
    public async Task SwipeAsync_LikeAgainAfterUnmatch_DoesNotRematch()
    {
        AstrologyMatches.Matching.Domain.Match match = await AddMatchWithTargetAsync();
        _dbContext.Swipes.Add(new Swipe(_targetUserId, _userId, SwipeDecision.Like, DateTime.UtcNow));
        await _dbContext.SaveChangesAsync(CancellationToken.None);
        await _service.UnmatchAsync(_targetUserId, match.Id, CancellationToken.None);

        SwipeResultDto result = await _service.SwipeAsync(
            _userId,
            new CreateSwipeRequest { TargetUserId = _targetUserId, Decision = "like" },
            CancellationToken.None);

        Assert.False(result.IsMatch);
        Assert.False(match.IsActive);
    }

    private async Task<AstrologyMatches.Matching.Domain.Match> AddMatchWithTargetAsync()
    {
        var firstId = _userId.CompareTo(_targetUserId) <= 0 ? _userId : _targetUserId;
        var secondId = _userId.CompareTo(_targetUserId) <= 0 ? _targetUserId : _userId;
        var match = new AstrologyMatches.Matching.Domain.Match(firstId, secondId, DateTime.UtcNow);
        _dbContext.Matches.Add(match);
        await _dbContext.SaveChangesAsync(CancellationToken.None);
        return match;
    }
}
