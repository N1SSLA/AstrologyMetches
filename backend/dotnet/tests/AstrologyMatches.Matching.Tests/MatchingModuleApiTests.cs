using AstrologyMatches.Matching.Application.Contracts;
using AstrologyMatches.Matching.Domain;
using AstrologyMatches.Matching.Infrastructure.Contracts;
using AstrologyMatches.Matching.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AstrologyMatches.Matching.Tests;

public class MatchingModuleApiTests
{
    private readonly Guid _userId = Guid.NewGuid();
    private readonly MatchingDbContext _dbContext;
    private readonly MatchingModuleApi _moduleApi;

    public MatchingModuleApiTests()
    {
        var options = new DbContextOptionsBuilder<MatchingDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _dbContext = new MatchingDbContext(options);
        _moduleApi = new MatchingModuleApi(_dbContext);
    }

    [Fact]
    public async Task IsActiveMatchParticipantAsync_Participant_ReturnsTrue()
    {
        Match match = await AddMatchAsync(_userId, Guid.NewGuid());

        bool result = await _moduleApi.IsActiveMatchParticipantAsync(match.Id, _userId, CancellationToken.None);

        Assert.True(result);
    }

    [Fact]
    public async Task IsActiveMatchParticipantAsync_NotParticipant_ReturnsFalse()
    {
        Match match = await AddMatchAsync(Guid.NewGuid(), Guid.NewGuid());

        bool result = await _moduleApi.IsActiveMatchParticipantAsync(match.Id, _userId, CancellationToken.None);

        Assert.False(result);
    }

    [Fact]
    public async Task GetActiveMatchesAsync_ReturnsPartnerIdsFromBothSides()
    {
        Guid partnerA = Guid.NewGuid();
        Guid partnerB = Guid.NewGuid();
        await AddMatchAsync(_userId, partnerA);
        await AddMatchAsync(partnerB, _userId);
        await AddMatchAsync(Guid.NewGuid(), Guid.NewGuid());

        IReadOnlyList<MatchInfo> matches = await _moduleApi.GetActiveMatchesAsync(_userId, CancellationToken.None);

        Assert.Equal(2, matches.Count);
        Assert.Contains(matches, m => m.PartnerUserId == partnerA);
        Assert.Contains(matches, m => m.PartnerUserId == partnerB);
    }

    [Fact]
    public async Task IsActiveMatchParticipantAsync_UnmatchedMatch_ReturnsFalse()
    {
        Match match = await AddMatchAsync(_userId, Guid.NewGuid());
        match.Unmatch(_userId);
        await _dbContext.SaveChangesAsync();

        bool result = await _moduleApi.IsActiveMatchParticipantAsync(match.Id, _userId, CancellationToken.None);

        Assert.False(result);
        MatchInfo? info = await _moduleApi.GetMatchAsync(match.Id, _userId, CancellationToken.None);
        Assert.NotNull(info);
        Assert.False(info!.IsActive);
    }

    [Fact]
    public async Task GetActiveMatchesAsync_UnmatchedMatch_NotReturned()
    {
        Match unmatched = await AddMatchAsync(_userId, Guid.NewGuid());
        unmatched.Unmatch(_userId);
        await AddMatchAsync(_userId, Guid.NewGuid());
        await _dbContext.SaveChangesAsync();

        IReadOnlyList<MatchInfo> matches = await _moduleApi.GetActiveMatchesAsync(_userId, CancellationToken.None);

        Assert.DoesNotContain(matches, m => m.MatchId == unmatched.Id);
        Assert.Single(matches);
    }

    private async Task<Match> AddMatchAsync(Guid userAId, Guid userBId)
    {
        var match = new Match(userAId, userBId, DateTime.UtcNow);
        _dbContext.Matches.Add(match);
        await _dbContext.SaveChangesAsync();
        return match;
    }
}
