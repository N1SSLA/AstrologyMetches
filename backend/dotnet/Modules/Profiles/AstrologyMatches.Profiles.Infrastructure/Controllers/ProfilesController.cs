using AstrologyMatches.Profiles.Application.Dtos;
using AstrologyMatches.Profiles.Application.Services;
using AstrologyMatches.Shared.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AstrologyMatches.Profiles.Infrastructure.Controllers;

/// <summary>
/// Анкета текущего пользователя: имя и данные рождения.
/// </summary>
[ApiController]
[Authorize]
[Route("api/profiles")]
public class ProfilesController : ControllerBase
{
    private readonly IProfileService _profileService;

    public ProfilesController(IProfileService profileService)
    {
        _profileService = profileService;
    }

    /// <summary>
    /// Моя анкета и данные рождения.
    /// </summary>
    [HttpGet("me")]
    [ProducesResponseType(typeof(ProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProfileDto>> GetMeAsync(CancellationToken cancellationToken)
    {
        ProfileDto profile = await _profileService.GetMyProfileAsync(User.GetUserId(), cancellationToken);
        return Ok(profile);
    }

    /// <summary>
    /// Анкета другого пользователя для страницы знакомства.
    /// </summary>
    [HttpGet("users/{userId:guid}")]
    [ProducesResponseType(typeof(PublicProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PublicProfileDto>> GetPublicProfileAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        PublicProfileDto profile = await _profileService.GetPublicProfileAsync(userId, cancellationToken);
        return Ok(profile);
    }

    /// <summary>
    /// Сохраняет анкету и данные рождения. Если анкеты ещё нет, создаёт её.
    /// </summary>
    [HttpPut("me")]
    [ProducesResponseType(typeof(ProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ProfileDto>> UpdateMeAsync(
        UpdateProfileRequest request,
        CancellationToken cancellationToken)
    {
        ProfileDto profile = await _profileService.UpdateMyProfileAsync(User.GetUserId(), request, cancellationToken);
        return Ok(profile);
    }
}
