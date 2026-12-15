using AstrologyMatches.Notifications.Application.Dtos;
using AstrologyMatches.Notifications.Domain;
using AstrologyMatches.Shared.Exceptions;
using AutoMapper;
using Microsoft.EntityFrameworkCore;

namespace AstrologyMatches.Notifications.Application.Services;

public class NotificationService : INotificationService
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 50;

    private readonly INotificationsDbContext _dbContext;
    private readonly IMapper _mapper;

    public NotificationService(INotificationsDbContext dbContext, IMapper mapper)
    {
        _dbContext = dbContext;
        _mapper = mapper;
    }

    public async Task<PagedResult<NotificationDto>> GetMyAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        if (page < 1)
        {
            throw new ValidationException("Номер страницы должен быть не меньше 1.");
        }

        if (pageSize < 1 || pageSize > MaxPageSize)
        {
            throw new ValidationException($"Размер страницы должен быть от 1 до {MaxPageSize}.");
        }

        IQueryable<Notification> myNotifications = _dbContext.Notifications
            .AsNoTracking()
            .Where(n => n.RecipientId == userId);

        int totalCount = await myNotifications.CountAsync(cancellationToken);

        List<Notification> notifications = await myNotifications
            .OrderByDescending(n => n.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<NotificationDto>(
            _mapper.Map<List<NotificationDto>>(notifications),
            totalCount,
            page,
            pageSize);
    }

    public async Task<UnreadCountDto> GetUnreadCountAsync(Guid userId, CancellationToken cancellationToken)
    {
        int count = await _dbContext.Notifications
            .CountAsync(n => n.RecipientId == userId && n.ReadAt == null, cancellationToken);

        return new UnreadCountDto(count);
    }

    public async Task MarkAsReadAsync(Guid userId, Guid notificationId, CancellationToken cancellationToken)
    {
        // Ищем сразу по получателю: на чужое уведомление отвечаем так же, как на несуществующее,
        // чтобы не выдавать, что оно существует
        Notification? notification = await _dbContext.Notifications
            .FirstOrDefaultAsync(n => n.Id == notificationId && n.RecipientId == userId, cancellationToken);

        if (notification == null)
        {
            throw new NotFoundException("Уведомление не найдено.");
        }

        notification.MarkAsRead(DateTime.UtcNow);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task MarkAllAsReadAsync(Guid userId, CancellationToken cancellationToken)
    {
        List<Notification> unreadNotifications = await _dbContext.Notifications
            .Where(n => n.RecipientId == userId && n.ReadAt == null)
            .ToListAsync(cancellationToken);

        DateTime now = DateTime.UtcNow;
        foreach (Notification notification in unreadNotifications)
        {
            notification.MarkAsRead(now);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
