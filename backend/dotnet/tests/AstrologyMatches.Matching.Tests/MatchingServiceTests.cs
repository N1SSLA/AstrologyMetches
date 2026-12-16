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
                    UserId = _targetUserId,
                    Name = "Анна",
                    Age = 27,
                    City = "Москва",
                    DateOfBirth = new DateOnly(1998, 3, 14)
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
                {
                    Aspects = new List<CompatibilityAspectContract>
                    {
                        new()
                        {
                            Title = "Луна в трине",
                            Description = "Эмоциональная связь",
                            IsHarmonious = true
                        }
                    }
                }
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
        CandidateCardContract expectedCard = new()
        {
            UserId = expectedUserId,
            ProfileId = expectedProfileId,
            Name = "Подходящая",
            Age = 25,
            Gender = "Женский",
            LookingFor = "Отношения",
            Interests = "Кофе, Кино",
            DateOfBirth = new DateOnly(2000, 8, 1)
        };
        _profilesApi
            .Setup(api => api.GetCandidateCardsAsync(
                _userId,
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<CandidateCardContract>
            {
                expectedCard,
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
        _profilesApi
            .Setup(api => api.GetCandidateCardsAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<CandidateCardContract> { expectedCard });

        IReadOnlyList<CandidateDto> candidates = await _service.GetCandidatesAsync(
            _userId,
            new CandidateFilterRequest
            {
                MinAge = 20,
                MaxAge = 30,
                Gender = "Женский",
                LookingFor = "Отношения",
                ZodiacSigns = new List<string> { "Leo" },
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
            new CandidateFilterRequest { ZodiacSigns = new List<string> { "Ophiuchus" } },
            CancellationToken.None));
    }

    [Fact]
    public async Task GetCandidatesAsync_AppliesAnyOfSelectedZodiacSigns()
    {
        Guid expectedUserId = Guid.NewGuid();
        CandidateCardContract expectedCard = new()
        {
            UserId = expectedUserId,
            Name = "Лев",
            DateOfBirth = new DateOnly(2000, 8, 1)
        };
        _profilesApi
            .Setup(api => api.GetCandidateCardsAsync(
                _userId,
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<CandidateCardContract>
            {
                expectedCard,
                new()
                {
                    UserId = Guid.NewGuid(),
                    Name = "Рак",
                    DateOfBirth = new DateOnly(2000, 7, 1)
                }
            });
        _profilesApi
            .Setup(api => api.GetCandidateCardsAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<CandidateCardContract> { expectedCard });

        IReadOnlyList<CandidateDto> candidates = await _service.GetCandidatesAsync(
            _userId,
            new CandidateFilterRequest { ZodiacSigns = new List<string> { "Leo", "Aries" } },
            CancellationToken.None);

        CandidateDto candidate = Assert.Single(candidates);
        Assert.Equal(expectedUserId, candidate.UserId);
    }

    [Fact]
    public async Task GetCandidatesAsync_ReusesSavedCompatibilityWithAspects()
    {
        IReadOnlyList<CandidateDto> candidates = await _service.GetCandidatesAsync(
            _userId,
            new CandidateFilterRequest(),
            CancellationToken.None);

        CandidateDto candidate = Assert.Single(candidates);
        Assert.Equal(91, candidate.MatchPercent);
        Assert.Equal("Сохранённая оценка", candidate.ScoreDescription);
        Assert.Equal("Луна в трине", Assert.Single(candidate.Aspects).Title);
        _astrologyApi.Verify(api => api.GetCompatibilityAsync(
            It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        _astrologyApi.Verify(api => api.GetSavedCompatibilitiesAsync(
            _userId,
            It.Is<IReadOnlyCollection<Guid>>(ids => ids.Contains(_targetUserId)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetCandidatesAsync_ReturnsRequestedPageAndEnrichesOnlySelectedProfiles()
    {
        Guid firstUserId = Guid.NewGuid();
        Guid secondUserId = Guid.NewGuid();
        Guid thirdUserId = Guid.NewGuid();
        List<CandidateCardContract> poolCards = new()
        {
            new() { UserId = firstUserId, Name = "Первая", DateOfBirth = new DateOnly(2000, 8, 1) },
            new() { UserId = secondUserId, Name = "Вторая", DateOfBirth = new DateOnly(2000, 8, 2) },
            new() { UserId = thirdUserId, Name = "Третья", DateOfBirth = new DateOnly(2000, 8, 3) }
        };
        _profilesApi
            .Setup(api => api.GetCandidateCardsAsync(
                _userId,
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(poolCards);

        List<Guid>? enrichedIds = null;
        _profilesApi
            .Setup(api => api.GetCandidateCardsAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyCollection<Guid> ids, CancellationToken _) =>
            {
                enrichedIds = ids.ToList();
                return poolCards.Where(card => ids.Contains(card.UserId)).ToList();
            });

        IReadOnlyList<CandidateDto> candidates = await _service.GetCandidatesAsync(
            _userId,
            new CandidateFilterRequest { Offset = 1, Limit = 1 },
            CancellationToken.None);

        CandidateDto candidate = Assert.Single(candidates);
        Assert.Equal(secondUserId, candidate.UserId);
        Assert.NotNull(enrichedIds);
        Assert.Equal(new[] { secondUserId }, enrichedIds!);
    }

    [Fact]
    public async Task GetCandidatesAsync_LimitOutOfRange_ThrowsValidationException()
    {
        await Assert.ThrowsAsync<ValidationException>(() => _service.GetCandidatesAsync(
            _userId,
            new CandidateFilterRequest { Limit = 21 },
            CancellationToken.None));
    }

    [Fact]
    public async Task GetLikedUsersAsync_ReturnsOnlyLikesNewestFirst()
    {
        Guid secondUserId = Guid.NewGuid();
        _dbContext.Swipes.Add(new Swipe(
            _userId,
            _targetUserId,
            SwipeDecision.Like,
            new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc)));
        _dbContext.Swipes.Add(new Swipe(
            _userId,
            secondUserId,
            SwipeDecision.Like,
            new DateTime(2026, 1, 2, 10, 0, 0, DateTimeKind.Utc)));
        _dbContext.Swipes.Add(new Swipe(
            _userId,
            Guid.NewGuid(),
            SwipeDecision.Pass,
            new DateTime(2026, 1, 3, 10, 0, 0, DateTimeKind.Utc)));
        await _dbContext.SaveChangesAsync(CancellationToken.None);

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
                    City = "Москва",
                    DateOfBirth = new DateOnly(2000, 4, 1)
                },
                new()
                {
                    UserId = secondUserId,
                    Name = "Мария",
                    Age = 26,
                    City = "Казань",
                    DateOfBirth = new DateOnly(2000, 8, 1)
                }
            });

        IReadOnlyList<LikedUserDto> likes = await _service.GetLikedUsersAsync(_userId, CancellationToken.None);

        Assert.Equal(2, likes.Count);
        Assert.Equal(secondUserId, likes[0].UserId);
        Assert.Equal("Мария", likes[0].Name);
        Assert.Equal("Лев", likes[0].ZodiacSign);
        Assert.Equal(new DateTime(2026, 1, 2, 10, 0, 0, DateTimeKind.Utc), likes[0].LikedAt);
        Assert.Equal(_targetUserId, likes[1].UserId);
        Assert.Equal("Овен", likes[1].ZodiacSign);
    }

    [Fact]
    public async Task GetLikeStatusAsync_ReturnsWhetherCurrentUserLikedTarget()
    {
        _dbContext.Swipes.Add(new Swipe(_userId, _targetUserId, SwipeDecision.Like, DateTime.UtcNow));
        await _dbContext.SaveChangesAsync(CancellationToken.None);

        LikeStatusDto liked = await _service.GetLikeStatusAsync(
            _userId,
            _targetUserId,
            CancellationToken.None);
        LikeStatusDto notLiked = await _service.GetLikeStatusAsync(
            _userId,
            Guid.NewGuid(),
            CancellationToken.None);

        Assert.True(liked.IsLiked);
        Assert.False(notLiked.IsLiked);
    }

    [Fact]
    public async Task UnlikeAsync_RemovesLikeFromHistoryAndStatus()
    {
        _dbContext.Swipes.Add(new Swipe(_userId, _targetUserId, SwipeDecision.Like, DateTime.UtcNow));
        await _dbContext.SaveChangesAsync(CancellationToken.None);

        await _service.UnlikeAsync(_userId, _targetUserId, CancellationToken.None);

        Assert.Empty(await _service.GetLikedUsersAsync(_userId, CancellationToken.None));
        LikeStatusDto status = await _service.GetLikeStatusAsync(
            _userId,
            _targetUserId,
            CancellationToken.None);
        Assert.False(status.IsLiked);
        Assert.Equal(0, await _dbContext.Swipes.CountAsync());
    }

    [Fact]
    public async Task UnlikeAsync_WhenNoLike_DoesNothing()
    {
        _dbContext.Swipes.Add(new Swipe(_userId, _targetUserId, SwipeDecision.Pass, DateTime.UtcNow));
        await _dbContext.SaveChangesAsync(CancellationToken.None);

        await _service.UnlikeAsync(_userId, _targetUserId, CancellationToken.None);

        Assert.Equal(1, await _dbContext.Swipes.CountAsync());
    }

    [Fact]
    public async Task SwipeAsync_RepeatedLike_DoesNotCreateSecondNewLikeNotification()
    {
        await _service.SwipeAsync(
            _userId,
            new CreateSwipeRequest { TargetUserId = _targetUserId, Decision = "like" },
            CancellationToken.None);
        await _service.SwipeAsync(
            _userId,
            new CreateSwipeRequest { TargetUserId = _targetUserId, Decision = "like" },
            CancellationToken.None);

        _notificationsApi.Verify(api => api.CreateAsync(
            It.Is<CreateNotificationRequest>(request => request.Kind == NotificationKind.NewLike),
            It.IsAny<CancellationToken>()), Times.Once);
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
