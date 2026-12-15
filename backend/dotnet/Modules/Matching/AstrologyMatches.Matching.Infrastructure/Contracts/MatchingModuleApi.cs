using AstrologyMatches.Matching.Application;
using AstrologyMatches.Matching.Application.Contracts;
using AstrologyMatches.Matching.Domain;
using Microsoft.EntityFrameworkCore;

namespace AstrologyMatches.Matching.Infrastructure.Contracts;

/// <summary>
/// Реализация публичного API модуля Matching для других модулей.
/// </summary>
public class MatchingModuleApi : IMatchingModuleApi
{
    // Размэтча (MATCH-5) пока нет, поэтому каждый существующий мэтч активен.
    // Когда у Match появится статус, IsActive нужно брать из него и фильтровать неактивные.
    private const bool IsActive = true;

    private readonly IMatchingDbContext _dbContext;

    public MatchingModuleApi(IMatchingDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<bool> IsActiveMatchParticipantAsync(Guid matchId, Guid userId, CancellationToken cancellationToken)
    {
        MatchInfo? match = await GetMatchAsync(matchId, userId, cancellationToken);
        return match != null && match.IsActive;
    }

    public async Task<IReadOnlyList<MatchInfo>> GetActiveMatchesAsync(Guid userId, CancellationToken cancellationToken)
    {
        List<Match> matches = await _dbContext.Matches
            .AsNoTracking()
            .Where(m => m.UserAId == userId || m.UserBId == userId)
            .ToListAsync(cancellationToken);

        return matches
            .Select(m => ToMatchInfo(m, userId))
            .ToList();
    }

    public async Task<MatchInfo?> GetMatchAsync(Guid matchId, Guid userId, CancellationToken cancellationToken)
    {
        Match? match = await _dbContext.Matches
            .AsNoTracking()
            .FirstOrDefaultAsync(
                m => m.Id == matchId && (m.UserAId == userId || m.UserBId == userId),
                cancellationToken);

        return match == null ? null : ToMatchInfo(match, userId);
    }

    private static MatchInfo ToMatchInfo(Match match, Guid userId)
    {
        Guid partnerUserId = match.UserAId == userId ? match.UserBId : match.UserAId;
        return new MatchInfo(match.Id, partnerUserId, IsActive, match.CreatedAt);
    }
}
