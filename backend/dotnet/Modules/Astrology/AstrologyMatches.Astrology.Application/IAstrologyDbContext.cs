using AstrologyMatches.Astrology.Domain;
using Microsoft.EntityFrameworkCore;

namespace AstrologyMatches.Astrology.Application;

/// <summary>
/// Доступ к таблицам модуля Astrology. Реализуется в Infrastructure (AstrologyDbContext).
/// </summary>
public interface IAstrologyDbContext
{
    DbSet<NatalChart> NatalCharts { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
