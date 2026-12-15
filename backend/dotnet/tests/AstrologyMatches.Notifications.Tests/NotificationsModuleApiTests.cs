using AstrologyMatches.Notifications.Application.Contracts;
using AstrologyMatches.Notifications.Domain;
using AstrologyMatches.Notifications.Infrastructure.Contracts;
using AstrologyMatches.Notifications.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AstrologyMatches.Notifications.Tests;

public class NotificationsModuleApiTests
{
    private static readonly Guid RecipientId = Guid.NewGuid();
    private static readonly Guid MatchId = Guid.NewGuid();

    // Каждый тест получает свою пустую БД в памяти, поэтому тесты не влияют друг на друга
    private readonly NotificationsDbContext _dbContext;
    private readonly NotificationsModuleApi _moduleApi;

    public NotificationsModuleApiTests()
    {
        var options = new DbContextOptionsBuilder<NotificationsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _dbContext = new NotificationsDbContext(options);
        _moduleApi = new NotificationsModuleApi(_dbContext);
    }

    [Fact]
    public async Task CreateAsync_ValidRequest_SavesNotification()
    {
        Guid actorId = Guid.NewGuid();
        var request = new CreateNotificationRequest(
            RecipientId, NotificationKind.NewMatch, "Новый мэтч", "У вас взаимная симпатия", actorId, MatchId);

        await _moduleApi.CreateAsync(request, CancellationToken.None);

        Notification saved = await _dbContext.Notifications.SingleAsync();
        Assert.Equal(RecipientId, saved.RecipientId);
        Assert.Equal(NotificationType.NewMatch, saved.Type);
        Assert.Equal("Новый мэтч", saved.Title);
        Assert.Equal("У вас взаимная симпатия", saved.Body);
        Assert.Equal(actorId, saved.ActorId);
        Assert.Equal(MatchId, saved.MatchId);
        Assert.False(saved.IsRead);
    }

    [Fact]
    public async Task CreateAsync_SkipIfUnreadExistsAndUnreadExists_DoesNotCreate()
    {
        await _moduleApi.CreateAsync(NewMessageRequest(skipIfUnreadExists: false), CancellationToken.None);

        await _moduleApi.CreateAsync(NewMessageRequest(skipIfUnreadExists: true), CancellationToken.None);

        Assert.Equal(1, await _dbContext.Notifications.CountAsync());
    }

    [Fact]
    public async Task CreateAsync_SkipIfUnreadExistsButAllRead_Creates()
    {
        await _moduleApi.CreateAsync(NewMessageRequest(skipIfUnreadExists: false), CancellationToken.None);
        Notification first = await _dbContext.Notifications.SingleAsync();
        first.MarkAsRead(DateTime.UtcNow);
        await _dbContext.SaveChangesAsync();

        await _moduleApi.CreateAsync(NewMessageRequest(skipIfUnreadExists: true), CancellationToken.None);

        Assert.Equal(2, await _dbContext.Notifications.CountAsync());
    }

    private static CreateNotificationRequest NewMessageRequest(bool skipIfUnreadExists)
    {
        return new CreateNotificationRequest(
            RecipientId,
            NotificationKind.NewMessage,
            "Новое сообщение",
            "Вам написали",
            ActorId: Guid.NewGuid(),
            MatchId: MatchId,
            SkipIfUnreadExists: skipIfUnreadExists);
    }
}
