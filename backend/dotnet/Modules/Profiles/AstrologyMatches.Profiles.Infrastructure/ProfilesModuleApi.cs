using AstrologyMatches.Profiles.Application;
using AstrologyMatches.Profiles.Application.Contracts;
using AstrologyMatches.Profiles.Domain;
using Microsoft.EntityFrameworkCore;

namespace AstrologyMatches.Profiles.Infrastructure;

/// <summary>
/// Реализация публичного API модуля Profiles для других модулей.
/// </summary>
public class ProfilesModuleApi : IProfilesModuleApi
{
    private readonly IProfilesDbContext _dbContext;

    public ProfilesModuleApi(IProfilesDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<BirthDataContract?> GetBirthDataAsync(Guid userId, CancellationToken cancellationToken)
    {
        var profile = await _dbContext.Profiles
            .Where(p => p.UserId == userId)
            .Select(p => new { p.Name, p.BirthData })
            .FirstOrDefaultAsync(cancellationToken);

        if (profile?.BirthData == null)
        {
            return null;
        }

        BirthData birthData = profile.BirthData;
        return new BirthDataContract
        {
            Name = profile.Name,
            DateOfBirth = birthData.DateOfBirth,
            TimeOfBirth = birthData.TimeOfBirth,
            City = birthData.City,
            TimeZone = birthData.TimeZone,
            HideBirthTime = birthData.HideBirthTime
        };
    }
}
