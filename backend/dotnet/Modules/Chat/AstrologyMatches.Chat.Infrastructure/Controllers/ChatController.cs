using AstrologyMatches.Chat.Application.Dtos;
using AstrologyMatches.Chat.Application.Services;
using AstrologyMatches.Shared.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AstrologyMatches.Chat.Infrastructure.Controllers;

/// <summary>
/// Список чатов, история переписки и отметка о прочтении. Отправка сообщений — через хаб /hubs/chat.
/// </summary>
[ApiController]
[Authorize]
[Route("api/chat")]
public class ChatController : ControllerBase
{
    private readonly IChatService _chatService;

    public ChatController(IChatService chatService)
    {
        _chatService = chatService;
    }

    /// <summary>
    /// Чаты по всем активным мэтчам текущего пользователя, сначала самые свежие.
    /// </summary>
    [HttpGet("chats")]
    [ProducesResponseType(typeof(IReadOnlyList<ChatListItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<ChatListItemDto>>> GetChatsAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<ChatListItemDto> chats = await _chatService.GetChatsAsync(User.GetUserId(), cancellationToken);
        return Ok(chats);
    }

    /// <summary>
    /// Страница истории чата по возрастанию времени. Следующую (более старую) страницу
    /// запрашивайте с before = SentAt первого сообщения текущей страницы.
    /// </summary>
    [HttpGet("chats/{matchId:guid}/messages")]
    [ProducesResponseType(typeof(IReadOnlyList<MessageDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<MessageDto>>> GetMessagesAsync(
        Guid matchId,
        [FromQuery] DateTime? before,
        CancellationToken cancellationToken,
        [FromQuery] int limit = ChatService.DefaultPageSize)
    {
        IReadOnlyList<MessageDto> messages = await _chatService.GetMessagesAsync(
            User.GetUserId(), matchId, before, limit, cancellationToken);
        return Ok(messages);
    }

    /// <summary>
    /// Отмечает прочитанными все сообщения собеседника в чате.
    /// </summary>
    [HttpPost("chats/{matchId:guid}/read")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> MarkAsReadAsync(Guid matchId, CancellationToken cancellationToken)
    {
        await _chatService.MarkAsReadAsync(User.GetUserId(), matchId, cancellationToken);
        return NoContent();
    }
}
