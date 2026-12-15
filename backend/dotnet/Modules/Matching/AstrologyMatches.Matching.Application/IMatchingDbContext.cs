using AstrologyMatches.Matching.Domain;
using Microsoft.EntityFrameworkCore;

namespace AstrologyMatches.Matching.Application;

/// <summary>
/// Доступ к таблицам модуля Matching. Реализуется в Infrastructure (MatchingDbContext).
/// </summary>
public interface IMatchingDbContext
{
    DbSet<Swipe> Swipes { get; }

    DbSet<Match> Matches { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
