using AstrologyMatches.Matching.Application.Dtos;

namespace AstrologyMatches.Matching.Application.Services;

/// <summary>
/// Сценарии ленты кандидатов, свайпов и мэтчей.
/// </summary>
public interface IMatchingService
{
    /// <summary>
    /// Лента кандидатов, ещё не свайпнутых текущим пользователем.
    /// </summary>
    Task<IReadOnlyList<CandidateDto>> GetCandidatesAsync(
        Guid userId,
        CandidateFilterRequest filter,
        CancellationToken cancellationToken);

    /// <summary>
    /// Сохраняет свайп и создаёт мэтч при взаимном лайке.
    /// </summary>
    Task<SwipeResultDto> SwipeAsync(
        Guid userId,
        CreateSwipeRequest request,
        CancellationToken cancellationToken);

    /// <summary>
    /// Активные мэтчи текущего пользователя.
    /// </summary>
    Task<IReadOnlyList<MatchDto>> GetMatchesAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Разрывает мэтч: он пропадает у обоих, чат закрывается, повторно сматчиться нельзя.
    /// </summary>
    Task UnmatchAsync(Guid userId, Guid matchId, CancellationToken cancellationToken);
}
