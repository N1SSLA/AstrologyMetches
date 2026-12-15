using AstrologyMatches.Chat.Application.Dtos;
using AstrologyMatches.Chat.Application.Services;
using AstrologyMatches.Shared.Authentication;
using AstrologyMatches.Shared.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace AstrologyMatches.Chat.Infrastructure.Hubs;

/// <summary>
/// Чат в реальном времени (/hubs/chat). Клиент входит в чат мэтча и отправляет сообщения,
/// а все участники чата получают событие MessageReceived. После размэтча — событие ChatClosed. История — через REST (api/chat).
/// </summary>
/// <remarks>
/// ExceptionHandlingMiddleware работает только для HTTP-запросов, а не для вызовов хаба.
/// Текст обычного исключения SignalR от клиента скрывает, поэтому ошибки, понятные пользователю
/// (нет доступа, пустое сообщение), превращаем в HubException: его текст клиент получит как есть.
/// </remarks>
[Authorize]
public class ChatHub : Hub
{
    public const string MessageReceivedEvent = "MessageReceived";
    public const string ChatClosedEvent = "ChatClosed";

    private readonly IChatService _chatService;

    public ChatHub(IChatService chatService)
    {
        _chatService = chatService;
    }

    /// <summary>
    /// Клиент вызывает при открытии экрана чата, чтобы получать новые сообщения.
    /// </summary>
    public async Task JoinChatAsync(Guid matchId)
    {
        Guid userId = Context.User!.GetUserId();

        try
        {
            await _chatService.EnsureCanAccessAsync(userId, matchId, Context.ConnectionAborted);
        }
        catch (ForbiddenException exception)
        {
            throw new HubException(exception.Message);
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, GetGroupName(matchId), Context.ConnectionAborted);
    }

    /// <summary>
    /// Клиент вызывает при закрытии экрана чата.
    /// </summary>
    public async Task LeaveChatAsync(Guid matchId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, GetGroupName(matchId), Context.ConnectionAborted);
    }

    /// <summary>
    /// Сохраняет сообщение и рассылает его участникам чата.
    /// </summary>
    public async Task SendMessageAsync(Guid matchId, string body)
    {
        Guid userId = Context.User!.GetUserId();

        MessageDto message;
        try
        {
            message = await _chatService.SendMessageAsync(userId, matchId, body, Context.ConnectionAborted);
        }
        catch (Exception exception) when (exception is ForbiddenException or ValidationException)
        {
            throw new HubException(exception.Message);
        }

        await Clients.Group(GetGroupName(matchId)).SendAsync(MessageReceivedEvent, message, Context.ConnectionAborted);
    }

    /// <summary>
    /// Клиент вызывает после успешного размэтча (POST api/matching/matches/{matchId}/unmatch),
    /// чтобы собеседник сразу узнал, что чат закрыт.
    /// </summary>
    /// <remarks>
    /// Matching не может сам сообщить Chat о размэтче: Chat зависит от Matching, обратная ссылка дала бы цикл.
    /// Поэтому сигнал идёт от клиента, а хаб перепроверяет, что мэтч действительно разорван,
    /// чтобы событие нельзя было отправить для живого чата.
    /// </remarks>
    public async Task CloseChatAsync(Guid matchId)
    {
        Guid userId = Context.User!.GetUserId();

        bool isClosed;
        try
        {
            isClosed = await _chatService.IsChatClosedAsync(userId, matchId, Context.ConnectionAborted);
        }
        catch (ForbiddenException exception)
        {
            throw new HubException(exception.Message);
        }

        if (!isClosed)
        {
            throw new HubException("Мэтч ещё активен: сначала разорвите его.");
        }

        await Clients.Group(GetGroupName(matchId)).SendAsync(
            ChatClosedEvent, new ChatClosedDto(matchId), Context.ConnectionAborted);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, GetGroupName(matchId), Context.ConnectionAborted);
    }

    private static string GetGroupName(Guid matchId)
    {
        return $"match-{matchId}";
    }
}
