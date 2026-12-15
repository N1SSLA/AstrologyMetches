using AstrologyMatches.Notifications.Application;
using AstrologyMatches.Notifications.Application.Contracts;
using AstrologyMatches.Notifications.Application.Dtos;
using AstrologyMatches.Notifications.Domain;
using AstrologyMatches.Notifications.Infrastructure.Contracts;
using AstrologyMatches.Notifications.Infrastructure.Hubs;
using AstrologyMatches.Notifications.Infrastructure.Persistence;
using AutoMapper;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace AstrologyMatches.Notifications.Tests;

public class NotificationsModuleApiTests
{
    private static readonly Guid RecipientId = Guid.NewGuid();
    private static readonly Guid MatchId = Guid.NewGuid();

    // Каждый тест получает свою пустую БД в памяти, поэтому тесты не влияют друг на друга
    private readonly NotificationsDbContext _dbContext;
    private readonly Mock<IClientProxy> _recipientClient = new();
    private readonly NotificationsModuleApi _moduleApi;

    public NotificationsModuleApiTests()
    {
        var options = new DbContextOptionsBuilder<NotificationsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _dbContext = new NotificationsDbContext(options);

        // Clients.User(recipientId) возвращает мок клиента, чтобы проверить, что ему отправили
        var hubClients = new Mock<IHubClients>();
        hubClients.Setup(clients => clients.User(RecipientId.ToString())).Returns(_recipientClient.Object);
        var hubContext = new Mock<IHubContext<NotificationsHub>>();
        hubContext.Setup(context => context.Clients).Returns(hubClients.Object);

        var mapperConfiguration = new MapperConfiguration(
            config => config.AddProfile<NotificationsMappingProfile>(), NullLoggerFactory.Instance);

        _moduleApi = new NotificationsModuleApi(_dbContext, hubContext.Object, mapperConfiguration.CreateMapper());
    }

    [Fact]
    public async Task CreateAsync_Saved_SendsNotificationReceivedToRecipient()
    {
        await _moduleApi.CreateAsync(NewMessageRequest(skipIfUnreadExists: false), CancellationToken.None);

        Notification saved = await _dbContext.Notifications.SingleAsync();
        // SendAsync — метод-расширение, поэтому проверяем метод интерфейса SendCoreAsync, который он вызывает
        _recipientClient.Verify(client => client.SendCoreAsync(
            NotificationsHub.NotificationReceivedEvent,
            It.Is<object?[]>(args => args.Length == 1 && ((NotificationDto)args[0]!).Id == saved.Id),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_SkippedBecauseUnreadExists_SendsNothing()
    {
        await _moduleApi.CreateAsync(NewMessageRequest(skipIfUnreadExists: false), CancellationToken.None);

        await _moduleApi.CreateAsync(NewMessageRequest(skipIfUnreadExists: true), CancellationToken.None);

        _recipientClient.Verify(client => client.SendCoreAsync(
            It.IsAny<string>(), It.IsAny<object?[]>(), It.IsAny<CancellationToken>()), Times.Once);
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
