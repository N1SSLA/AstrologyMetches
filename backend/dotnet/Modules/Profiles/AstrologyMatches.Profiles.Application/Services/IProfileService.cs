using AstrologyMatches.Profiles.Application.Dtos;

namespace AstrologyMatches.Profiles.Application.Services;

/// <summary>
/// Просмотр и сохранение анкеты и данных рождения текущего пользователя.
/// </summary>
public interface IProfileService
{
    Task<ProfileDto> GetMyProfileAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Публичная анкета пользователя без данных, которые скрыл владелец.
    /// </summary>
    Task<PublicProfileDto> GetPublicProfileAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Сохраняет анкету. Если анкеты ещё нет, создаёт её.
    /// </summary>
    Task<ProfileDto> UpdateMyProfileAsync(Guid userId, UpdateProfileRequest request, CancellationToken cancellationToken);
}
