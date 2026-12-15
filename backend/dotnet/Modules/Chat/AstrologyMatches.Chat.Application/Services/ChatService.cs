using AstrologyMatches.Astrology.Application.Contracts;
using AstrologyMatches.Chat.Application.Dtos;
using AstrologyMatches.Chat.Domain;
using AstrologyMatches.Matching.Application.Contracts;
using AstrologyMatches.Notifications.Application.Contracts;
using AstrologyMatches.Profiles.Application.Contracts;
using AstrologyMatches.Shared.Exceptions;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AstrologyMatches.Chat.Application.Services;

public class ChatService : IChatService
{
    public const int DefaultPageSize = 50;
    public const int MaxPageSize = 100;

    private const int NotificationPreviewLength = 100;

    private readonly IChatDbContext _dbContext;
    private readonly IMatchingModuleApi _matchingApi;
    private readonly IProfilesModuleApi _profilesApi;
    private readonly IAstrologyModuleApi _astrologyApi;
    private readonly INotificationsModuleApi _notificationsApi;
    private readonly IMapper _mapper;
    private readonly ILogger<ChatService> _logger;

    public ChatService(
        IChatDbContext dbContext,
        IMatchingModuleApi matchingApi,
        IProfilesModuleApi profilesApi,
        IAstrologyModuleApi astrologyApi,
        INotificationsModuleApi notificationsApi,
        IMapper mapper,
        ILogger<ChatService> logger)
    {
        _dbContext = dbContext;
        _matchingApi = matchingApi;
        _profilesApi = profilesApi;
        _astrologyApi = astrologyApi;
        _notificationsApi = notificationsApi;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task EnsureCanAccessAsync(Guid userId, Guid matchId, CancellationToken cancellationToken)
    {
        await GetActiveMatchAsync(userId, matchId, cancellationToken);
    }

    public async Task<bool> IsChatClosedAsync(Guid userId, Guid matchId, CancellationToken cancellationToken)
    {
        MatchInfo? match = await _matchingApi.GetMatchAsync(matchId, userId, cancellationToken);
        if (match == null)
        {
            throw new ForbiddenException("Нет доступа к этому чату.");
        }

        return !match.IsActive;
    }

    public async Task<MessageDto> SendMessageAsync(Guid userId, Guid matchId, string? body, CancellationToken cancellationToken)
    {
        MatchInfo match = await GetActiveMatchAsync(userId, matchId, cancellationToken);
        ChatRoom chat = await GetOrCreateChatAsync(matchId, cancellationToken);

        var message = new Message(chat.Id, userId, body, DateTime.UtcNow);
        _dbContext.Messages.Add(message);
        await _dbContext.SaveChangesAsync(cancellationToken);

        // SkipIfUnreadExists: пока у собеседника висит непрочитанное уведомление по этому чату, новое не создаём,
        // иначе каждое сообщение превращалось бы в отдельное уведомление
        await _notificationsApi.CreateAsync(
            new CreateNotificationRequest(
                match.PartnerUserId,
                NotificationKind.NewMessage,
                "Новое сообщение",
                ToPreview(message.Body),
                ActorId: userId,
                MatchId: matchId,
                SkipIfUnreadExists: true),
            cancellationToken);

        return _mapper.Map<MessageDto>(message);
    }

    public async Task<IReadOnlyList<ChatListItemDto>> GetChatsAsync(Guid userId, CancellationToken cancellationToken)
    {
        // Список строим от активных мэтчей, а не от таблицы chats: чат появляется только с первым сообщением
        IReadOnlyList<MatchInfo> matches = await _matchingApi.GetActiveMatchesAsync(userId, cancellationToken);
        if (matches.Count == 0)
        {
            return Array.Empty<ChatListItemDto>();
        }

        List<Guid> matchIds = matches.Select(m => m.MatchId).ToList();
        List<ChatRoom> chats = await _dbContext.ChatRooms
            .AsNoTracking()
            .Where(c => matchIds.Contains(c.MatchId))
            .ToListAsync(cancellationToken);
        List<Guid> chatIds = chats.Select(c => c.Id).ToList();

        List<Message> lastMessages = await _dbContext.Messages
            .AsNoTracking()
            .Where(m => chatIds.Contains(m.ChatId))
            .GroupBy(m => m.ChatId)
            .Select(group => group.OrderByDescending(m => m.SentAt).First())
            .ToListAsync(cancellationToken);

        var unreadCounts = await _dbContext.Messages
            .Where(m => chatIds.Contains(m.ChatId) && m.SenderId != userId && m.ReadAt == null)
            .GroupBy(m => m.ChatId)
            .Select(group => new { ChatId = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);

        List<Guid> partnerIds = matches.Select(m => m.PartnerUserId).ToList();
        IReadOnlyList<CandidateCardContract> partnerCards =
            await _profilesApi.GetCandidateCardsAsync(partnerIds, cancellationToken);
        IReadOnlyDictionary<Guid, int> compatibilityPercents =
            await _astrologyApi.GetSavedCompatibilityPercentsAsync(userId, partnerIds, cancellationToken);

        var items = new List<ChatListItemDto>();
        foreach (MatchInfo match in matches)
        {
            ChatRoom? chat = chats.FirstOrDefault(c => c.MatchId == match.MatchId);
            Message? lastMessage = chat == null ? null : lastMessages.FirstOrDefault(m => m.ChatId == chat.Id);
            int unreadCount = chat == null ? 0 : unreadCounts.FirstOrDefault(u => u.ChatId == chat.Id)?.Count ?? 0;
            CandidateCardContract? partner = partnerCards.FirstOrDefault(p => p.UserId == match.PartnerUserId);
            int? compatibilityPercent = compatibilityPercents.TryGetValue(match.PartnerUserId, out int percent)
                ? percent
                : null;

            items.Add(new ChatListItemDto(
                match.MatchId,
                match.PartnerUserId,
                partner?.ProfileId,
                partner?.Name,
                partner?.MainPhotoUrl,
                compatibilityPercent,
                lastMessage == null ? null : _mapper.Map<MessageDto>(lastMessage),
                unreadCount,
                lastMessage?.SentAt ?? match.CreatedAt));
        }

        return items
            .OrderByDescending(item => item.LastActivityAt)
            .ToList();
    }

    public async Task<IReadOnlyList<MessageDto>> GetMessagesAsync(
        Guid userId,
        Guid matchId,
        DateTime? before,
        int limit,
        CancellationToken cancellationToken)
    {
        if (limit < 1 || limit > MaxPageSize)
        {
            throw new ValidationException($"Параметр limit должен быть от 1 до {MaxPageSize}.");
        }

        await GetActiveMatchAsync(userId, matchId, cancellationToken);

        ChatRoom? chat = await FindChatAsync(matchId, cancellationToken);
        if (chat == null)
        {
            return Array.Empty<MessageDto>();
        }

        IQueryable<Message> query = _dbContext.Messages
            .AsNoTracking()
            .Where(m => m.ChatId == chat.Id);

        if (before != null)
        {
            query = query.Where(m => m.SentAt < before.Value);
        }

        // Берём самые новые сообщения перед before, а отдаём по возрастанию времени: так фронту удобнее рисовать
        List<Message> messages = await query
            .OrderByDescending(m => m.SentAt)
            .Take(limit)
            .ToListAsync(cancellationToken);
        messages.Reverse();

        return _mapper.Map<List<MessageDto>>(messages);
    }

    public async Task MarkAsReadAsync(Guid userId, Guid matchId, CancellationToken cancellationToken)
    {
        await GetActiveMatchAsync(userId, matchId, cancellationToken);

        ChatRoom? chat = await FindChatAsync(matchId, cancellationToken);
        if (chat == null)
        {
            return;
        }

        List<Message> unreadMessages = await _dbContext.Messages
            .Where(m => m.ChatId == chat.Id && m.SenderId != userId && m.ReadAt == null)
            .ToListAsync(cancellationToken);

        DateTime now = DateTime.UtcNow;
        foreach (Message message in unreadMessages)
        {
            message.MarkAsRead(now);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<MatchInfo> GetActiveMatchAsync(Guid userId, Guid matchId, CancellationToken cancellationToken)
    {
        MatchInfo? match = await _matchingApi.GetMatchAsync(matchId, userId, cancellationToken);

        // Не участник и неактивный мэтч (после размэтча) выглядят одинаково: доступа к чату нет
        if (match == null || !match.IsActive)
        {
            throw new ForbiddenException("Нет доступа к этому чату.");
        }

        return match;
    }

    private Task<ChatRoom?> FindChatAsync(Guid matchId, CancellationToken cancellationToken)
    {
        return _dbContext.ChatRooms.FirstOrDefaultAsync(c => c.MatchId == matchId, cancellationToken);
    }

    private async Task<ChatRoom> GetOrCreateChatAsync(Guid matchId, CancellationToken cancellationToken)
    {
        ChatRoom? existingChat = await FindChatAsync(matchId, cancellationToken);
        if (existingChat != null)
        {
            return existingChat;
        }

        var chat = new ChatRoom(matchId, DateTime.UtcNow);
        _dbContext.ChatRooms.Add(chat);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            return chat;
        }
        catch (DbUpdateException)
        {
            // Оба участника одновременно отправили первое сообщение: второй чат не прошёл уникальный индекс match_id.
            // Убираем наш несохранённый чат из контекста и берём тот, что успел создаться
            _logger.LogInformation("Чат для мэтча {MatchId} уже создан параллельным запросом", matchId);
            _dbContext.ChatRooms.Remove(chat);

            return await FindChatAsync(matchId, cancellationToken)
                ?? throw new InvalidOperationException($"Не удалось создать чат для мэтча {matchId}.");
        }
    }

    private static string ToPreview(string body)
    {
        return body.Length <= NotificationPreviewLength ? body : body[..NotificationPreviewLength] + "…";
    }
}
