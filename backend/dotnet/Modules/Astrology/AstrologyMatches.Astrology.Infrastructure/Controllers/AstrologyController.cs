using AstrologyMatches.Astrology.Application.Dtos;
using AstrologyMatches.Astrology.Application.Services;
using AstrologyMatches.Shared.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AstrologyMatches.Astrology.Infrastructure.Controllers;

/// <summary>
/// Натальная карта текущего пользователя.
/// </summary>
[ApiController]
[Authorize]
[Route("api/astrology")]
public class AstrologyController : ControllerBase
{
    private readonly IAstrologyService _astrologyService;

    public AstrologyController(IAstrologyService astrologyService)
    {
        _astrologyService = astrologyService;
    }

    /// <summary>
    /// Знаки планет и баланс стихий текущего пользователя.
    /// </summary>
    [HttpGet("me/natal-profile")]
    [ProducesResponseType(typeof(NatalProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<NatalProfileDto>> GetMyNatalProfileAsync(CancellationToken cancellationToken)
    {
        NatalProfileDto profile = await _astrologyService.GetMyNatalProfileAsync(User.GetUserId(), cancellationToken);
        return Ok(profile);
    }

    /// <summary>
    /// Координаты и часовой пояс города для формы профиля.
    /// </summary>
    [HttpGet("city-info")]
    [ProducesResponseType(typeof(CityInfoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<CityInfoDto>> GetCityInfoAsync(
        [FromQuery] string? city,
        CancellationToken cancellationToken)
    {
        CityInfoDto cityInfo = await _astrologyService.GetCityInfoAsync(city ?? string.Empty, cancellationToken);
        return Ok(cityInfo);
    }

    /// <summary>
    /// Совместимость текущего пользователя с другим пользователем.
    /// </summary>
    [HttpGet("compatibility/{userId:guid}")]
    [ProducesResponseType(typeof(CompatibilityDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CompatibilityDto>> GetCompatibilityAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        CompatibilityDto compatibility = await _astrologyService.GetCompatibilityAsync(
            User.GetUserId(),
            userId,
            cancellationToken);
        return Ok(compatibility);
    }

    /// <summary>
    /// SVG натальной карты текущего пользователя.
    /// </summary>
    [HttpGet("me/chart")]
    [Produces("image/svg+xml")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMyChartAsync(CancellationToken cancellationToken)
    {
        byte[] svg = await _astrologyService.GetMyChartSvgAsync(User.GetUserId(), cancellationToken);
        return File(svg, "image/svg+xml");
    }
}
