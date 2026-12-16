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

        // Для фильтрации ленты фото не нужны: ссылки подписываем только для выбранной порции
        return profiles.Select(profile => CreateCard(profile, Array.Empty<string>())).ToList();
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
            .ToListAsync(cancellationToken);

        var photosByProfile = photos
            .GroupBy(photo => photo.ProfileId)
            .ToDictionary(
                group => group.Key,
                group => group
                    .OrderByDescending(photo => photo.IsMain)
                    .ThenBy(photo => photo.Position)
                    .ToList());

        var cards = new List<CandidateCardContract>();
        IEnumerable<Profile> orderedProfiles = userIds == null
            ? profiles
            : userIds.Select(id => profiles.FirstOrDefault(profile => profile.UserId == id)).OfType<Profile>();

        foreach (Profile profile in orderedProfiles)
        {
            photosByProfile.TryGetValue(profile.Id, out List<ProfilePhoto>? profilePhotos);
            profilePhotos ??= new List<ProfilePhoto>();

            var photoUrls = new List<string>();
            foreach (ProfilePhoto photo in profilePhotos)
            {
                photoUrls.Add(await _photoStorage.GetDownloadUrlAsync(photo.ObjectKey));
            }

            cards.Add(CreateCard(profile, photoUrls));
        }

        return cards;
    }

    private static CandidateCardContract CreateCard(Profile profile, IReadOnlyList<string> photoUrls)
    {
        return new CandidateCardContract
        {
            UserId = profile.UserId,
            ProfileId = profile.Id,
            Name = profile.Name,
            Age = CalculateAge(profile.BirthData?.DateOfBirth),
            City = string.IsNullOrWhiteSpace(profile.ResidenceCity)
                ? profile.BirthData?.City
                : profile.ResidenceCity,
            ResidenceCity = profile.ResidenceCity,
            Gender = profile.Gender,
            LookingFor = profile.LookingFor,
            Interests = profile.Interests,
            DateOfBirth = profile.BirthData?.DateOfBirth,
            HasBirthTime = profile.BirthData?.TimeOfBirth != null,
            MainPhotoUrl = photoUrls.FirstOrDefault(),
            PhotoUrls = photoUrls
        };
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
