namespace AstrologyMatches.Matching.Application.Contracts;

/// <summary>
/// Публичный API модуля Matching для других модулей (Chat).
/// </summary>
public interface IMatchingModuleApi
{
    /// <summary>
    /// true, если мэтч существует, активен и пользователь — его участник.
    /// </summary>
    Task<bool> IsActiveMatchParticipantAsync(Guid matchId, Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Активные мэтчи пользователя.
    /// </summary>
    Task<IReadOnlyList<MatchInfo>> GetActiveMatchesAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Мэтч по Id (любого статуса) или null, если его нет или пользователь не его участник.
    /// </summary>
    Task<MatchInfo?> GetMatchAsync(Guid matchId, Guid userId, CancellationToken cancellationToken);
}
