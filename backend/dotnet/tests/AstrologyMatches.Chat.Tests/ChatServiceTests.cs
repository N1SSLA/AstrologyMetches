using AstrologyMatches.Astrology.Application.Contracts;
using AstrologyMatches.Chat.Application;
using AstrologyMatches.Chat.Application.Dtos;
using AstrologyMatches.Chat.Application.Services;
using AstrologyMatches.Chat.Domain;
using AstrologyMatches.Chat.Infrastructure.Persistence;
using AstrologyMatches.Matching.Application.Contracts;
using AstrologyMatches.Notifications.Application.Contracts;
using AstrologyMatches.Profiles.Application.Contracts;
using AstrologyMatches.Shared.Exceptions;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace AstrologyMatches.Chat.Tests;

public class ChatServiceTests
{
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _partnerId = Guid.NewGuid();
    private readonly Guid _matchId = Guid.NewGuid();
    private readonly DateTime _matchCreatedAt = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

    // Мэтчи, которые «знает» мок модуля Matching. Тест может добавить свои или сделать мэтч неактивным
    private readonly List<(Guid UserId, MatchInfo Match)> _matches = new();

    // Каждый тест получает свою пустую БД в памяти, поэтому тесты не влияют друг на друга
    private readonly ChatDbContext _dbContext;
    private readonly Mock<INotificationsModuleApi> _notificationsApi = new();
    private readonly Guid _partnerProfileId = Guid.NewGuid();
    private readonly ChatService _service;

    public ChatServiceTests()
    {
        var options = new DbContextOptionsBuilder<ChatDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _dbContext = new ChatDbContext(options);

        AddMatch(_userId, new MatchInfo(_matchId, _partnerId, IsActive: true, _matchCreatedAt));
        AddMatch(_partnerId, new MatchInfo(_matchId, _userId, IsActive: true, _matchCreatedAt));

        var matchingApi = new Mock<IMatchingModuleApi>();
        matchingApi
            .Setup(api => api.GetMatchAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid matchId, Guid userId, CancellationToken _) =>
                _matches.Where(m => m.UserId == userId && m.Match.MatchId == matchId).Select(m => m.Match).FirstOrDefault());
        matchingApi
            .Setup(api => api.GetActiveMatchesAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid userId, CancellationToken _) =>
                _matches.Where(m => m.UserId == userId && m.Match.IsActive).Select(m => m.Match).ToList());

        var profilesApi = new Mock<IProfilesModuleApi>();
        profilesApi
            .Setup(api => api.GetCandidateCardsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<CandidateCardContract>
            {
                new() { UserId = _partnerId, ProfileId = _partnerProfileId, Name = "Анна", MainPhotoUrl = "http://photo" }
            });

        // Совместимость посчитана только с основным партнёром; для остальных пар её ещё нет
        var astrologyApi = new Mock<IAstrologyModuleApi>();
        astrologyApi
            .Setup(api => api.GetSavedCompatibilitiesAsync(_userId, It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, SavedCompatibilityContract>
            {
                [_partnerId] = new SavedCompatibilityContract(87, "Отличная пара")
            });

        var mapperConfiguration = new MapperConfiguration(
            config => config.AddProfile<ChatMappingProfile>(), NullLoggerFactory.Instance);

        _service = new ChatService(
            _dbContext,
            matchingApi.Object,
            profilesApi.Object,
            astrologyApi.Object,
            _notificationsApi.Object,
            mapperConfiguration.CreateMapper(),
            NullLogger<ChatService>.Instance);
    }

    [Fact]
    public async Task SendMessageAsync_NotParticipant_ThrowsForbiddenException()
    {
        Guid strangerMatchId = Guid.NewGuid();

        await Assert.ThrowsAsync<ForbiddenException>(
            () => _service.SendMessageAsync(_userId, strangerMatchId, "Привет", CancellationToken.None));
    }

    [Fact]
    public async Task SendMessageAsync_InactiveMatch_ThrowsForbiddenException()
    {
        MakeMatchInactive();

        await Assert.ThrowsAsync<ForbiddenException>(
            () => _service.SendMessageAsync(_userId, _matchId, "Привет", CancellationToken.None));
    }

    [Fact]
    public async Task SendMessageAsync_EmptyBody_ThrowsValidationException()
    {
        await Assert.ThrowsAsync<ValidationException>(
            () => _service.SendMessageAsync(_userId, _matchId, "  ", CancellationToken.None));
    }

    [Fact]
    public async Task SendMessageAsync_FirstMessage_CreatesChatAndSavesMessage()
    {
        MessageDto result = await _service.SendMessageAsync(_userId, _matchId, "Привет", CancellationToken.None);

        ChatRoom chat = await _dbContext.ChatRooms.SingleAsync();
        Message saved = await _dbContext.Messages.SingleAsync();
        Assert.Equal(_matchId, chat.MatchId);
        Assert.Equal(chat.Id, saved.ChatId);
        Assert.Equal(_userId, saved.SenderId);
        Assert.Equal(saved.Id, result.Id);
        Assert.Equal("Привет", result.Body);
    }

    [Fact]
    public async Task SendMessageAsync_SecondMessage_ReusesChat()
    {
        await _service.SendMessageAsync(_userId, _matchId, "Привет", CancellationToken.None);

        await _service.SendMessageAsync(_partnerId, _matchId, "И тебе привет", CancellationToken.None);

        Assert.Equal(1, await _dbContext.ChatRooms.CountAsync());
        Assert.Equal(2, await _dbContext.Messages.CountAsync());
    }

    [Fact]
    public async Task SendMessageAsync_Valid_NotifiesRecipient()
    {
        await _service.SendMessageAsync(_userId, _matchId, "Привет", CancellationToken.None);

        _notificationsApi.Verify(api => api.CreateAsync(
            It.Is<CreateNotificationRequest>(r =>
                r.RecipientId == _partnerId
                && r.Kind == NotificationKind.NewMessage
                && r.ActorId == _userId
                && r.MatchId == _matchId
                && r.Body == "Привет"
                && r.SkipIfUnreadExists),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetChatsAsync_MatchWithoutMessages_ReturnedWithNullLastMessage()
    {
        IReadOnlyList<ChatListItemDto> chats = await _service.GetChatsAsync(_userId, CancellationToken.None);

        ChatListItemDto chat = Assert.Single(chats);
        Assert.Equal(_matchId, chat.MatchId);
        Assert.Equal(_partnerId, chat.PartnerUserId);
        Assert.Equal("Анна", chat.PartnerName);
        Assert.Equal(_partnerProfileId, chat.PartnerProfileId);
        Assert.Equal(87, chat.CompatibilityPercent);
        Assert.Null(chat.LastMessage);
        Assert.Equal(0, chat.UnreadCount);
        Assert.Equal(_matchCreatedAt, chat.LastActivityAt);
    }

    [Fact]
    public async Task GetChatsAsync_SortedByLastActivity()
    {
        // Второй мэтч новее первого, но в первом есть сообщение ещё позже — он должен быть сверху
        Guid newerMatchId = Guid.NewGuid();
        AddMatch(_userId, new MatchInfo(newerMatchId, Guid.NewGuid(), IsActive: true, _matchCreatedAt.AddDays(1)));
        ChatRoom chat = await AddChatAsync(_matchId);
        await AddMessageAsync(chat, _partnerId, _matchCreatedAt.AddDays(2));

        IReadOnlyList<ChatListItemDto> chats = await _service.GetChatsAsync(_userId, CancellationToken.None);

        Assert.Equal(new[] { _matchId, newerMatchId }, chats.Select(c => c.MatchId));
    }

    [Fact]
    public async Task GetChatsAsync_UnreadCountsOnlyPartnerMessages()
    {
        ChatRoom chat = await AddChatAsync(_matchId);
        await AddMessageAsync(chat, _userId, _matchCreatedAt.AddMinutes(1));
        await AddMessageAsync(chat, _partnerId, _matchCreatedAt.AddMinutes(2));
        Message lastMessage = await AddMessageAsync(chat, _partnerId, _matchCreatedAt.AddMinutes(3));

        IReadOnlyList<ChatListItemDto> chats = await _service.GetChatsAsync(_userId, CancellationToken.None);

        ChatListItemDto item = Assert.Single(chats);
        Assert.Equal(2, item.UnreadCount);
        Assert.Equal(lastMessage.Id, item.LastMessage!.Id);
    }

    [Fact]
    public async Task GetChatsAsync_InactiveMatch_ChatNotReturned()
    {
        MakeMatchInactive();

        IReadOnlyList<ChatListItemDto> chats = await _service.GetChatsAsync(_userId, CancellationToken.None);

        Assert.Empty(chats);
    }

    [Fact]
    public async Task GetMessagesAsync_NotParticipant_ThrowsForbiddenException()
    {
        await Assert.ThrowsAsync<ForbiddenException>(
            () => _service.GetMessagesAsync(Guid.NewGuid(), _matchId, null, 50, CancellationToken.None));
    }

    [Fact]
    public async Task GetMessagesAsync_LimitOutOfRange_ThrowsValidationException()
    {
        await Assert.ThrowsAsync<ValidationException>(
            () => _service.GetMessagesAsync(_userId, _matchId, null, ChatService.MaxPageSize + 1, CancellationToken.None));
    }

    [Fact]
    public async Task GetMessagesAsync_WithBefore_ReturnsOlderPageWithoutDuplicates()
    {
        ChatRoom chat = await AddChatAsync(_matchId);
        for (int i = 0; i < 60; i++)
        {
            await AddMessageAsync(chat, _partnerId, _matchCreatedAt.AddMinutes(i));
        }

        IReadOnlyList<MessageDto> firstPage = await _service.GetMessagesAsync(_userId, _matchId, null, 50, CancellationToken.None);
        IReadOnlyList<MessageDto> secondPage = await _service.GetMessagesAsync(
            _userId, _matchId, firstPage[0].SentAt, 50, CancellationToken.None);

        Assert.Equal(50, firstPage.Count);
        Assert.Equal(10, secondPage.Count);
        Assert.True(firstPage[0].SentAt < firstPage[^1].SentAt);
        List<Guid> allIds = secondPage.Concat(firstPage).Select(m => m.Id).ToList();
        Assert.Equal(60, allIds.Distinct().Count());
    }

    [Fact]
    public async Task MarkAsReadAsync_MarksOnlyPartnerMessages()
    {
        ChatRoom chat = await AddChatAsync(_matchId);
        Message myMessage = await AddMessageAsync(chat, _userId, _matchCreatedAt.AddMinutes(1));
        Message partnerMessage = await AddMessageAsync(chat, _partnerId, _matchCreatedAt.AddMinutes(2));

        await _service.MarkAsReadAsync(_userId, _matchId, CancellationToken.None);

        Assert.Null(myMessage.ReadAt);
        Assert.NotNull(partnerMessage.ReadAt);
    }

    [Fact]
    public async Task GetChatsAsync_CompatibilityNotCalculated_PercentIsNull()
    {
        Guid otherMatchId = Guid.NewGuid();
        AddMatch(_userId, new MatchInfo(otherMatchId, Guid.NewGuid(), IsActive: true, _matchCreatedAt));

        IReadOnlyList<ChatListItemDto> chats = await _service.GetChatsAsync(_userId, CancellationToken.None);

        Assert.Null(chats.Single(c => c.MatchId == otherMatchId).CompatibilityPercent);
    }

    [Fact]
    public async Task GetMessagesAsync_AfterUnmatch_ThrowsForbiddenException()
    {
        MakeMatchInactive();

        await Assert.ThrowsAsync<ForbiddenException>(
            () => _service.GetMessagesAsync(_userId, _matchId, null, 50, CancellationToken.None));
    }

    [Fact]
    public async Task IsChatClosedAsync_ActiveMatch_ReturnsFalse()
    {
        Assert.False(await _service.IsChatClosedAsync(_userId, _matchId, CancellationToken.None));
    }

    [Fact]
    public async Task IsChatClosedAsync_AfterUnmatch_ReturnsTrue()
    {
        MakeMatchInactive();

        Assert.True(await _service.IsChatClosedAsync(_userId, _matchId, CancellationToken.None));
    }

    [Fact]
    public async Task IsChatClosedAsync_NotParticipant_ThrowsForbiddenException()
    {
        await Assert.ThrowsAsync<ForbiddenException>(
            () => _service.IsChatClosedAsync(Guid.NewGuid(), _matchId, CancellationToken.None));
    }

    private void AddMatch(Guid userId, MatchInfo match)
    {
        _matches.Add((userId, match));
    }

    private void MakeMatchInactive()
    {
        for (int i = 0; i < _matches.Count; i++)
        {
            if (_matches[i].Match.MatchId == _matchId)
            {
                _matches[i] = (_matches[i].UserId, _matches[i].Match with { IsActive = false });
            }
        }
    }

    private async Task<ChatRoom> AddChatAsync(Guid matchId)
    {
        var chat = new ChatRoom(matchId, _matchCreatedAt);
        _dbContext.ChatRooms.Add(chat);
        await _dbContext.SaveChangesAsync();
        return chat;
    }

    private async Task<Message> AddMessageAsync(ChatRoom chat, Guid senderId, DateTime sentAt)
    {
        var message = new Message(chat.Id, senderId, "Сообщение", sentAt);
        _dbContext.Messages.Add(message);
        await _dbContext.SaveChangesAsync();
        return message;
    }
}
