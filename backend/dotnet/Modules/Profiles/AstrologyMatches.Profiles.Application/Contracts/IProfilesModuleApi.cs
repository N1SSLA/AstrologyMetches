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

    /// <summary>
    /// Есть ли у пользователя заполненная анкета.
    /// </summary>
    Task<bool> UserHasProfileAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Карточки кандидатов в порядке переданных Id. Пользователи без анкеты пропускаются.
    /// </summary>
    Task<IReadOnlyList<CandidateCardContract>> GetCandidateCardsAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken);

    /// <summary>
    /// Краткие карточки для фильтрации ленты без фото: чужие анкеты с данными рождения,
    /// кроме исключённых, не более limit штук.
    /// </summary>
    Task<IReadOnlyList<CandidateCardContract>> GetCandidateCardsAsync(
        Guid excludeUserId,
        IReadOnlyCollection<Guid> excludedUserIds,
        int limit,
        CancellationToken cancellationToken);
}
