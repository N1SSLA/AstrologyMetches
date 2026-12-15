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

    private Match()
    {
    }

    public Match(Guid userAId, Guid userBId, DateTime createdAt)
    {
        Id = Guid.NewGuid();
        UserAId = userAId;
        UserBId = userBId;
        CreatedAt = createdAt;
    }
}
