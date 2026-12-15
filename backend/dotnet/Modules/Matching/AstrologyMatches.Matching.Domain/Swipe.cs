namespace AstrologyMatches.Matching.Domain;

/// <summary>
/// Свайп пользователя по чужой анкете.
/// </summary>
public class Swipe
{
    public Guid Id { get; private set; }

    public Guid FromUserId { get; private set; }

    public Guid ToUserId { get; private set; }

    public SwipeDecision Decision { get; private set; }

    public DateTime CreatedAt { get; private set; }

    private Swipe()
    {
    }

    public Swipe(Guid fromUserId, Guid toUserId, SwipeDecision decision, DateTime createdAt)
    {
        Id = Guid.NewGuid();
        FromUserId = fromUserId;
        ToUserId = toUserId;
        Decision = decision;
        CreatedAt = createdAt;
    }

    public void Update(SwipeDecision decision, DateTime createdAt)
    {
        Decision = decision;
        CreatedAt = createdAt;
    }
}
