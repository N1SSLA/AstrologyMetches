namespace AstrologyMatches.Profiles.Application.Contracts;

/// <summary>
/// Публичный API модуля Profiles для других модулей.
/// </summary>
public interface IProfilesModuleApi
{
    /// <summary>
    /// Данные рождения пользователя или null, если анкета не заполнена.
    /// </summary>
    Task<BirthDataContract?> GetBirthDataAsync(Guid userId, CancellationToken cancellationToken);
}
