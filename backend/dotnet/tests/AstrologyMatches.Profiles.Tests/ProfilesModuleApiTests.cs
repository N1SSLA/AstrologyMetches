using AstrologyMatches.Profiles.Application.Contracts;
using AstrologyMatches.Profiles.Application.Storage;
using AstrologyMatches.Profiles.Domain;
using AstrologyMatches.Profiles.Infrastructure;
using AstrologyMatches.Profiles.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace AstrologyMatches.Profiles.Tests;

public class ProfilesModuleApiTests
{
    private readonly ProfilesDbContext _dbContext;
    private readonly Mock<IPhotoStorage> _photoStorage = new();
    private readonly ProfilesModuleApi _moduleApi;

    public ProfilesModuleApiTests()
    {
        var options = new DbContextOptionsBuilder<ProfilesDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _dbContext = new ProfilesDbContext(options);

        _photoStorage
            .Setup(storage => storage.GetDownloadUrlAsync(It.IsAny<string>()))
            .ReturnsAsync((string objectKey) => $"http://storage/{objectKey}");

        _moduleApi = new ProfilesModuleApi(_dbContext, _photoStorage.Object);
    }

    [Fact]
    public async Task GetCandidateCardsAsync_ReturnsAllPhotosWithMainFirst()
    {
        var userId = Guid.NewGuid();
        var profile = new Profile(userId, "Юлия");
        profile.SetBirthData(new BirthData(
            profile.Id,
            new DateOnly(1997, 8, 12),
            new TimeOnly(10, 30),
            "Пермь",
            "Asia/Yekaterinburg",
            false));
        _dbContext.Profiles.Add(profile);

        var firstPhoto = new ProfilePhoto(profile.Id, "image/jpeg", 1, false);
        var mainPhoto = new ProfilePhoto(profile.Id, "image/jpeg", 2, true);
        var thirdPhoto = new ProfilePhoto(profile.Id, "image/jpeg", 3, false);
        _dbContext.ProfilePhotos.AddRange(firstPhoto, mainPhoto, thirdPhoto);
        await _dbContext.SaveChangesAsync();

        IReadOnlyList<CandidateCardContract> cards = await _moduleApi.GetCandidateCardsAsync(
            new[] { userId },
            CancellationToken.None);

        CandidateCardContract card = Assert.Single(cards);
        Assert.Equal(3, card.PhotoUrls.Count);
        Assert.Equal($"http://storage/{mainPhoto.ObjectKey}", card.PhotoUrls[0]);
        Assert.Equal($"http://storage/{firstPhoto.ObjectKey}", card.PhotoUrls[1]);
        Assert.Equal($"http://storage/{thirdPhoto.ObjectKey}", card.PhotoUrls[2]);
        Assert.Equal(card.PhotoUrls[0], card.MainPhotoUrl);
    }

    [Fact]
    public async Task GetCandidateCardsPool_DoesNotLoadPhotos()
    {
        var userId = Guid.NewGuid();
        var profile = new Profile(userId, "Для ленты");
        profile.SetBirthData(new BirthData(
            profile.Id,
            new DateOnly(1997, 8, 12),
            new TimeOnly(10, 30),
            "Пермь",
            "Asia/Yekaterinburg",
            false));
        _dbContext.Profiles.Add(profile);
        _dbContext.ProfilePhotos.Add(new ProfilePhoto(profile.Id, "image/jpeg", 1, true));
        await _dbContext.SaveChangesAsync();

        IReadOnlyList<CandidateCardContract> cards = await _moduleApi.GetCandidateCardsAsync(
            Guid.NewGuid(),
            Array.Empty<Guid>(),
            10,
            CancellationToken.None);

        CandidateCardContract card = Assert.Single(cards);
        Assert.Equal(userId, card.UserId);
        Assert.Empty(card.PhotoUrls);
        Assert.Null(card.MainPhotoUrl);
        _photoStorage.Verify(
            storage => storage.GetDownloadUrlAsync(It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task GetCandidateCardsAsync_WithoutPhotos_ReturnsEmptyPhotoLists()
    {
        var userId = Guid.NewGuid();
        var profile = new Profile(userId, "Без фото");
        profile.SetBirthData(new BirthData(
            profile.Id,
            new DateOnly(1995, 3, 1),
            null,
            "Москва",
            "Europe/Moscow",
            true));
        _dbContext.Profiles.Add(profile);
        await _dbContext.SaveChangesAsync();

        IReadOnlyList<CandidateCardContract> cards = await _moduleApi.GetCandidateCardsAsync(
            new[] { userId },
            CancellationToken.None);

        CandidateCardContract card = Assert.Single(cards);
        Assert.Empty(card.PhotoUrls);
        Assert.Null(card.MainPhotoUrl);
    }
}
