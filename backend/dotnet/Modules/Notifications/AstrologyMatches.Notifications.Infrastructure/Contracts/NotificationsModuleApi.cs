using AstrologyMatches.Notifications.Application;
using AstrologyMatches.Notifications.Application.Contracts;
using AstrologyMatches.Notifications.Application.Dtos;
using AstrologyMatches.Notifications.Domain;
using AstrologyMatches.Notifications.Infrastructure.Hubs;
using AutoMapper;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace AstrologyMatches.Notifications.Infrastructure.Contracts;

/// <summary>
/// Реализация публичного API модуля Notifications для других модулей.
/// </summary>
public class NotificationsModuleApi : INotificationsModuleApi
{
    private readonly INotificationsDbContext _dbContext;
    private readonly IHubContext<NotificationsHub> _hubContext;
    private readonly IMapper _mapper;

    public NotificationsModuleApi(
        INotificationsDbContext dbContext,
        IHubContext<NotificationsHub> hubContext,
        IMapper mapper)
    {
        _dbContext = dbContext;
        _hubContext = hubContext;
        _mapper = mapper;
    }

    public async Task CreateAsync(CreateNotificationRequest request, CancellationToken cancellationToken)
    {
        NotificationType type = ToNotificationType(request.Kind);

        if (request.SkipIfUnreadExists)
        {
            bool unreadExists = await _dbContext.Notifications.AnyAsync(
                n => n.RecipientId == request.RecipientId
                    && n.Type == type
                    && n.MatchId == request.MatchId
                    && n.ReadAt == null,
                cancellationToken);

            if (unreadExists)
            {
                return;
            }
        }

        var notification = new Notification(
            request.RecipientId,
            type,
            request.Title,
            request.Body,
            request.ActorId,
            request.MatchId,
            payload: null,
            DateTime.UtcNow);

        _dbContext.Notifications.Add(notification);
        await _dbContext.SaveChangesAsync(cancellationToken);

        // Сначала сохраняем, потом рассылаем: если пользователь сейчас не в сети, уведомление всё равно останется в списке
        NotificationDto dto = _mapper.Map<NotificationDto>(notification);
        await _hubContext.Clients
            .User(request.RecipientId.ToString())
            .SendAsync(NotificationsHub.NotificationReceivedEvent, dto, cancellationToken);
    }

    private static NotificationType ToNotificationType(NotificationKind kind)
    {
        return kind switch
        {
            NotificationKind.NewMatch => NotificationType.NewMatch,
            NotificationKind.NewLike => NotificationType.NewLike,
            NotificationKind.NewMessage => NotificationType.NewMessage,
            NotificationKind.DateRecommendation => NotificationType.DateRecommendation,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Неизвестный тип уведомления.")
        };
    }
}
