using AstrologyMatches.Profiles.Application;
using AstrologyMatches.Profiles.Application.Contracts;
using AstrologyMatches.Profiles.Application.Storage;
using AstrologyMatches.Profiles.Domain;
using Microsoft.EntityFrameworkCore;

namespace AstrologyMatches.Profiles.Infrastructure;

/// <summary>
/// Реализация публичного API модуля Profiles для других модулей.
/// </summary>
public class ProfilesModuleApi : IProfilesModuleApi
{
    private readonly IProfilesDbContext _dbContext;
    private readonly IPhotoStorage _photoStorage;

    public ProfilesModuleApi(IProfilesDbContext dbContext, IPhotoStorage photoStorage)
    {
        _dbContext = dbContext;
        _photoStorage = photoStorage;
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

    public Task<bool> UserHasProfileAsync(Guid userId, CancellationToken cancellationToken)
    {
        return _dbContext.Profiles.AnyAsync(profile => profile.UserId == userId, cancellationToken);
    }

    public async Task<IReadOnlyList<CandidateCardContract>> GetCandidateCardsAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken)
    {
        if (userIds.Count == 0)
        {
            return Array.Empty<CandidateCardContract>();
        }

        List<Profile> profiles = await _dbContext.Profiles
            .Include(profile => profile.BirthData)
            .Where(profile => userIds.Contains(profile.UserId))
            .ToListAsync(cancellationToken);

        return await BuildCardsAsync(profiles, userIds, cancellationToken);
    }

    public async Task<IReadOnlyList<CandidateCardContract>> GetCandidateCardsAsync(
        Guid excludeUserId,
        IReadOnlyCollection<Guid> excludedUserIds,
        int limit,
        CancellationToken cancellationToken)
    {
        if (limit <= 0)
        {
            return Array.Empty<CandidateCardContract>();
        }

        List<Profile> profiles = await _dbContext.Profiles
            .Include(profile => profile.BirthData)
            .Where(profile => profile.UserId != excludeUserId
                && !excludedUserIds.Contains(profile.UserId)
                && profile.BirthData != null)
            .OrderBy(profile => profile.Id)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return await BuildCardsAsync(profiles, null, cancellationToken);
    }

    private async Task<IReadOnlyList<CandidateCardContract>> BuildCardsAsync(
        List<Profile> profiles,
        IReadOnlyCollection<Guid>? userIds,
        CancellationToken cancellationToken)
    {
        if (profiles.Count == 0)
        {
            return Array.Empty<CandidateCardContract>();
        }

        List<Guid> profileIds = profiles.Select(profile => profile.Id).ToList();
        List<ProfilePhoto> photos = await _dbContext.ProfilePhotos
            .Where(photo => profileIds.Contains(photo.ProfileId))
            .OrderBy(photo => photo.Position)
            .ToListAsync(cancellationToken);

        var cards = new List<CandidateCardContract>();
        IEnumerable<Profile> orderedProfiles = userIds == null
            ? profiles
            : userIds.Select(id => profiles.FirstOrDefault(profile => profile.UserId == id)).OfType<Profile>();

        foreach (Profile profile in orderedProfiles)
        {
            ProfilePhoto? photo = photos.FirstOrDefault(item => item.ProfileId == profile.Id && item.IsMain)
                ?? photos.FirstOrDefault(item => item.ProfileId == profile.Id);

            string? photoUrl = photo == null
                ? null
                : await _photoStorage.GetDownloadUrlAsync(photo.ObjectKey);

            cards.Add(new CandidateCardContract
            {
                UserId = profile.UserId,
                ProfileId = profile.Id,
                Name = profile.Name,
                Age = CalculateAge(profile.BirthData?.DateOfBirth),
                City = profile.BirthData?.City,
                HasBirthTime = profile.BirthData?.TimeOfBirth != null,
                MainPhotoUrl = photoUrl
            });
        }

        return cards;
    }

    private static int? CalculateAge(DateOnly? dateOfBirth)
    {
        if (dateOfBirth == null)
        {
            return null;
        }

        DateOnly today = DateOnly.FromDateTime(DateTime.UtcNow);
        int age = today.Year - dateOfBirth.Value.Year;
        if (dateOfBirth.Value > today.AddYears(-age))
        {
            age--;
        }

        return age;
    }
}
