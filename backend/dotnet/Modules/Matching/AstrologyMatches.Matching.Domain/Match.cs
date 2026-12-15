using AstrologyMatches.Shared.Exceptions;

namespace AstrologyMatches.Matching.Domain;

/// <summary>
/// Взаимный лайк двух пользователей.
/// </summary>
public class Match
{
    public Guid Id { get; private set; }

    public Guid UserAId { get; private set; }

    public Guid UserBId { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public MatchStatus Status { get; private set; }

    /// <summary>
    /// Кто разорвал мэтч; null, пока мэтч активен.
    /// </summary>
    public Guid? UnmatchedBy { get; private set; }

    public bool IsActive => Status == MatchStatus.Active;

    private Match()
    {
    }

    public Match(Guid userAId, Guid userBId, DateTime createdAt)
    {
        Id = Guid.NewGuid();
        UserAId = userAId;
        UserBId = userBId;
        CreatedAt = createdAt;
        Status = MatchStatus.Active;
    }

    public bool HasParticipant(Guid userId)
    {
        return UserAId == userId || UserBId == userId;
    }

    /// <summary>
    /// Разрывает мэтч. Разорвать может только участник, и только активный мэтч.
    /// </summary>
    public void Unmatch(Guid userId)
    {
        if (!HasParticipant(userId))
        {
            throw new ForbiddenException("Разорвать мэтч может только его участник.");
        }

        if (!IsActive)
        {
            throw new ValidationException("Мэтч уже разорван.");
        }

        Status = MatchStatus.Unmatched;
        UnmatchedBy = userId;
    }
}
