using AstrologyMatches.Profiles.Application.Dtos;
using AstrologyMatches.Profiles.Domain;
using AstrologyMatches.Shared.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AstrologyMatches.Profiles.Application.Services;

public class ProfileService : IProfileService
{
    private readonly IProfilesDbContext _dbContext;
    // Полное имя: в Domain есть свой класс Profile, и using AutoMapper сделал бы имя Profile неоднозначным
    private readonly AutoMapper.IMapper _mapper;
    private readonly ILogger<ProfileService> _logger;

    public ProfileService(
        IProfilesDbContext dbContext,
        AutoMapper.IMapper mapper,
        ILogger<ProfileService> logger)
    {
        _dbContext = dbContext;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<ProfileDto> GetMyProfileAsync(Guid userId, CancellationToken cancellationToken)
    {
        Profile? profile = await _dbContext.Profiles
            .Include(p => p.BirthData)
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (profile == null)
        {
            throw new NotFoundException("Профиль не найден. Заполните профиль.");
        }

        return _mapper.Map<ProfileDto>(profile);
    }

    public async Task<PublicProfileDto> GetPublicProfileAsync(Guid userId, CancellationToken cancellationToken)
    {
        Profile? profile = await _dbContext.Profiles
            .Include(p => p.BirthData)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        if (profile == null)
        {
            throw new NotFoundException("Профиль не найден.");
        }

        PublicProfileDto dto = _mapper.Map<PublicProfileDto>(profile);
        return dto with { Age = CalculateAge(profile.BirthData?.DateOfBirth) };
    }

    public async Task<ProfileDto> UpdateMyProfileAsync(
        Guid userId,
        UpdateProfileRequest request,
        CancellationToken cancellationToken)
    {
        if (request.DateOfBirth > DateOnly.FromDateTime(DateTime.UtcNow))
        {
            throw new ValidationException("Дата рождения не может быть в будущем.");
        }

        Profile? profile = await _dbContext.Profiles
            .Include(p => p.BirthData)
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);

        if (profile == null)
        {
            profile = new Profile(userId, request.Name);
            _dbContext.Profiles.Add(profile);
        }
        else
        {
            profile.Rename(request.Name);
        }

        profile.UpdateDetails(
            request.Bio?.Trim() ?? string.Empty,
            request.Gender?.Trim() ?? string.Empty,
            request.Interests?.Trim() ?? string.Empty,
            request.LookingFor?.Trim() ?? string.Empty,
            request.ResidenceCity?.Trim() ?? string.Empty);

        if (profile.BirthData == null)
        {
            var birthData = new BirthData(
                profile.Id,
                request.DateOfBirth,
                request.TimeOfBirth,
                request.City,
                request.TimeZone,
                request.HideBirthTime);
            profile.SetBirthData(birthData);
        }
        else
        {
            profile.BirthData.Update(
                request.DateOfBirth,
                request.TimeOfBirth,
                request.City,
                request.TimeZone,
                request.HideBirthTime);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Сохранён профиль {ProfileId} пользователя {UserId}", profile.Id, userId);

        return _mapper.Map<ProfileDto>(profile);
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
