using AstrologyMatches.Astrology.Application.Contracts;
using AstrologyMatches.Matching.Application.Dtos;
using AstrologyMatches.Matching.Application.Services;
using AstrologyMatches.Matching.Domain;
using AstrologyMatches.Matching.Infrastructure.Persistence;
using AstrologyMatches.Profiles.Application.Contracts;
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

        _service = new MatchingService(
            _dbContext,
            _profilesApi.Object,
            _astrologyApi.Object,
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
        Assert.Equal(88, match.MatchPercent);
    }
}
