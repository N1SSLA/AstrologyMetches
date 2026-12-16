using AstrologyMatches.Matching.Application.Dtos;
using AstrologyMatches.Matching.Application.Services;
using AstrologyMatches.Shared.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AstrologyMatches.Matching.Infrastructure.Controllers;

/// <summary>
/// Лента кандидатов, свайпы и мэтчи текущего пользователя.
/// </summary>
[ApiController]
[Authorize]
[Route("api/matching")]
public class MatchingController : ControllerBase
{
    private readonly IMatchingService _matchingService;

    public MatchingController(IMatchingService matchingService)
    {
        _matchingService = matchingService;
    }

    /// <summary>
    /// Карточки кандидатов с процентом совместимости.
    /// </summary>
    [HttpGet("candidates")]
    [ProducesResponseType(typeof(IReadOnlyList<CandidateDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<CandidateDto>>> GetCandidatesAsync(
        [FromQuery] CandidateFilterRequest filter,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<CandidateDto> candidates = await _matchingService.GetCandidatesAsync(
            User.GetUserId(),
            filter,
            cancellationToken);
        return Ok(candidates);
    }

    /// <summary>
    /// Свайп по анкете: like или pass.
    /// </summary>
    [HttpPost("swipes")]
    [ProducesResponseType(typeof(SwipeResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SwipeResultDto>> SwipeAsync(
        [FromBody] CreateSwipeRequest request,
        CancellationToken cancellationToken)
    {
        SwipeResultDto result = await _matchingService.SwipeAsync(
            User.GetUserId(),
            request,
            cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Активные мэтчи текущего пользователя.
    /// </summary>
    [HttpGet("matches")]
    [ProducesResponseType(typeof(IReadOnlyList<MatchDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<MatchDto>>> GetMatchesAsync(
        CancellationToken cancellationToken)
    {
        IReadOnlyList<MatchDto> matches = await _matchingService.GetMatchesAsync(
            User.GetUserId(),
            cancellationToken);
        return Ok(matches);
    }

    /// <summary>
    /// Разрывает мэтч: он пропадает у обоих, писать в чат больше нельзя. После этого вызовите в /hubs/chat
    /// CloseChatAsync(matchId), чтобы собеседник сразу увидел, что чат закрыт.
    /// </summary>
    [HttpPost("matches/{matchId:guid}/unmatch")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UnmatchAsync(Guid matchId, CancellationToken cancellationToken)
    {
        await _matchingService.UnmatchAsync(User.GetUserId(), matchId, cancellationToken);
        return NoContent();
    }
}
