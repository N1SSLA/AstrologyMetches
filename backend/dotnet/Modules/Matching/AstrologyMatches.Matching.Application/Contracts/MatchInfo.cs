namespace AstrologyMatches.Matching.Application.Contracts;

/// <summary>
/// Мэтч с точки зрения одного из его участников.
/// </summary>
/// <param name="PartnerUserId">Id второго участника мэтча.</param>
public record MatchInfo(Guid MatchId, Guid PartnerUserId, bool IsActive, DateTime CreatedAt);
