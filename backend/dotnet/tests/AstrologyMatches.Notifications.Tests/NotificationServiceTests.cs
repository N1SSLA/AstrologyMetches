using AstrologyMatches.Notifications.Application;
using AstrologyMatches.Notifications.Application.Dtos;
using AstrologyMatches.Notifications.Application.Services;
using AstrologyMatches.Notifications.Domain;
using AstrologyMatches.Notifications.Infrastructure.Persistence;
using AstrologyMatches.Shared.Exceptions;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace AstrologyMatches.Notifications.Tests;

public class NotificationServiceTests
{
    private readonly Guid _userId = Guid.NewGuid();
    private readonly DateTime _start = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

    // Каждый тест получает свою пустую БД в памяти, поэтому тесты не влияют друг на друга
    private readonly NotificationsDbContext _dbContext;
    private readonly NotificationService _service;

    public NotificationServiceTests()
    {
        var options = new DbContextOptionsBuilder<NotificationsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _dbContext = new NotificationsDbContext(options);

        var mapperConfiguration = new MapperConfiguration(
            config => config.AddProfile<NotificationsMappingProfile>(), NullLoggerFactory.Instance);

        _service = new NotificationService(_dbContext, mapperConfiguration.CreateMapper());
    }

    [Fact]
    public async Task GetMyAsync_ReturnsOnlyOwnNewestFirst()
    {
        Notification older = await AddNotificationAsync(_userId, _start);
        Notification newer = await AddNotificationAsync(_userId, _start.AddMinutes(1));
        await AddNotificationAsync(Guid.NewGuid(), _start.AddMinutes(2));

        PagedResult<NotificationDto> result = await _service.GetMyAsync(_userId, 1, 20, CancellationToken.None);

        Assert.Equal(2, result.TotalCount);
        Assert.Equal(new[] { newer.Id, older.Id }, result.Items.Select(n => n.Id));
        Assert.Equal("NewMatch", result.Items[0].Type);
    }

    [Fact]
    public async Task GetMyAsync_SecondPage_ReturnsRemainingItems()
    {
        for (int i = 0; i < 25; i++)
        {
            await AddNotificationAsync(_userId, _start.AddMinutes(i));
        }

        PagedResult<NotificationDto> firstPage = await _service.GetMyAsync(_userId, 1, 20, CancellationToken.None);
        PagedResult<NotificationDto> secondPage = await _service.GetMyAsync(_userId, 2, 20, CancellationToken.None);

        Assert.Equal(20, firstPage.Items.Count);
        Assert.Equal(5, secondPage.Items.Count);
        Assert.Equal(25, secondPage.TotalCount);
        Assert.Empty(firstPage.Items.Select(n => n.Id).Intersect(secondPage.Items.Select(n => n.Id)));
    }

    [Fact]
    public async Task GetMyAsync_PageSizeTooBig_ThrowsValidationException()
    {
        await Assert.ThrowsAsync<ValidationException>(
            () => _service.GetMyAsync(_userId, 1, NotificationService.MaxPageSize + 1, CancellationToken.None));
    }

    [Fact]
    public async Task MarkAsReadAsync_ForeignNotification_ThrowsNotFoundException()
    {
        Notification foreign = await AddNotificationAsync(Guid.NewGuid(), _start);

        await Assert.ThrowsAsync<NotFoundException>(
            () => _service.MarkAsReadAsync(_userId, foreign.Id, CancellationToken.None));
        Assert.Null(foreign.ReadAt);
    }

    [Fact]
    public async Task MarkAsReadAsync_Twice_KeepsFirstReadAt()
    {
        Notification notification = await AddNotificationAsync(_userId, _start);

        await _service.MarkAsReadAsync(_userId, notification.Id, CancellationToken.None);
        DateTime? firstReadAt = notification.ReadAt;
        await _service.MarkAsReadAsync(_userId, notification.Id, CancellationToken.None);

        Assert.NotNull(firstReadAt);
        Assert.Equal(firstReadAt, notification.ReadAt);
    }

    [Fact]
    public async Task GetUnreadCountAsync_AfterMarkAllAsRead_ReturnsZero()
    {
        await AddNotificationAsync(_userId, _start);
        await AddNotificationAsync(_userId, _start.AddMinutes(1));
        Notification foreign = await AddNotificationAsync(Guid.NewGuid(), _start);
        Assert.Equal(2, (await _service.GetUnreadCountAsync(_userId, CancellationToken.None)).Count);

        await _service.MarkAllAsReadAsync(_userId, CancellationToken.None);

        Assert.Equal(0, (await _service.GetUnreadCountAsync(_userId, CancellationToken.None)).Count);
        Assert.Null(foreign.ReadAt);
    }

    private async Task<Notification> AddNotificationAsync(Guid recipientId, DateTime createdAt)
    {
        var notification = new Notification(
            recipientId,
            NotificationType.NewMatch,
            "Новый мэтч",
            "У вас взаимная симпатия",
            actorId: null,
            matchId: null,
            payload: null,
            createdAt);
        _dbContext.Notifications.Add(notification);
        await _dbContext.SaveChangesAsync();
        return notification;
    }
}
