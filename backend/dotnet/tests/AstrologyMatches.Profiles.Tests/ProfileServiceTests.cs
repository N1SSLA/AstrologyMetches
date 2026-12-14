using AstrologyMatches.Profiles.Application;
using AstrologyMatches.Profiles.Application.Dtos;
using AstrologyMatches.Profiles.Application.Services;
using AstrologyMatches.Profiles.Domain;
using AstrologyMatches.Profiles.Infrastructure.Persistence;
using AstrologyMatches.Shared.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace AstrologyMatches.Profiles.Tests;

public class ProfileServiceTests
{
    private readonly Guid _userId = Guid.NewGuid();

    // Каждый тест получает свою пустую БД в памяти, поэтому тесты не влияют друг на друга
    private readonly ProfilesDbContext _dbContext;
    private readonly ProfileService _service;

    public ProfileServiceTests()
    {
        var options = new DbContextOptionsBuilder<ProfilesDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _dbContext = new ProfilesDbContext(options);

        var mapperConfiguration = new AutoMapper.MapperConfiguration(
            config => config.AddProfile<ProfilesMappingProfile>(), NullLoggerFactory.Instance);

        _service = new ProfileService(
            _dbContext,
            mapperConfiguration.CreateMapper(),
            NullLogger<ProfileService>.Instance);
    }

    [Fact]
    public async Task UpdateMyProfileAsync_NoProfile_CreatesProfileWithBirthData()
    {
        ProfileDto result = await _service.UpdateMyProfileAsync(_userId, CreateRequest(), CancellationToken.None);

        Assert.Equal("Юлия", result.Name);
        Assert.Equal("Пермь", result.BirthData!.City);

        Profile profile = await _dbContext.Profiles.Include(p => p.BirthData).SingleAsync();
        Assert.Equal(_userId, profile.UserId);
        Assert.NotNull(profile.BirthData);
    }

    [Fact]
    public async Task UpdateMyProfileAsync_ExistingProfile_UpdatesFields()
    {
        await _service.UpdateMyProfileAsync(_userId, CreateRequest(), CancellationToken.None);

        UpdateProfileRequest changed = CreateRequest() with { Name = "Юлия Новая", City = "Москва" };
        ProfileDto result = await _service.UpdateMyProfileAsync(_userId, changed, CancellationToken.None);

        Assert.Equal("Юлия Новая", result.Name);
        Assert.Equal("Москва", result.BirthData!.City);
        Assert.Single(await _dbContext.Profiles.ToListAsync());
    }

    [Fact]
    public async Task UpdateMyProfileAsync_FutureDate_ThrowsValidationException()
    {
        UpdateProfileRequest request = CreateRequest() with
        {
            DateOfBirth = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1))
        };

        await Assert.ThrowsAsync<ValidationException>(() =>
            _service.UpdateMyProfileAsync(_userId, request, CancellationToken.None));
    }

    [Fact]
    public async Task GetMyProfileAsync_NoProfile_ThrowsNotFoundException()
    {
        await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.GetMyProfileAsync(_userId, CancellationToken.None));
    }

    [Fact]
    public async Task GetMyProfileAsync_AfterUpdate_ReturnsSavedData()
    {
        await _service.UpdateMyProfileAsync(_userId, CreateRequest(), CancellationToken.None);

        ProfileDto result = await _service.GetMyProfileAsync(_userId, CancellationToken.None);

        Assert.Equal("Юлия", result.Name);
        Assert.Equal(new DateOnly(1997, 8, 12), result.BirthData!.DateOfBirth);
        Assert.Equal("Asia/Yekaterinburg", result.BirthData.TimeZone);
    }

    private static UpdateProfileRequest CreateRequest()
    {
        return new UpdateProfileRequest
        {
            Name = "Юлия",
            DateOfBirth = new DateOnly(1997, 8, 12),
            TimeOfBirth = new TimeOnly(14, 30),
            City = "Пермь",
            TimeZone = "Asia/Yekaterinburg",
            HideBirthTime = false
        };
    }
}
