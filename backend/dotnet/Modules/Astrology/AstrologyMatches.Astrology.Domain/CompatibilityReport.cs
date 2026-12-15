namespace AstrologyMatches.Astrology.Domain;

/// <summary>
/// Сохранённый отчёт о совместимости пары пользователей.
/// </summary>
public class CompatibilityReport
{
    public Guid Id { get; private set; }

    public Guid UserAId { get; private set; }

    public Guid UserBId { get; private set; }

    public DateTime CalculatedAt { get; private set; }

    public CompatibilityScore? Score { get; private set; }

    public List<CompatibilityAspect> Aspects { get; private set; } = new();

    private CompatibilityReport()
    {
    }

    public CompatibilityReport(Guid userAId, Guid userBId, DateTime calculatedAt)
    {
        Id = Guid.NewGuid();
        UserAId = userAId;
        UserBId = userBId;
        CalculatedAt = calculatedAt;
    }

    public void Update(DateTime calculatedAt)
    {
        CalculatedAt = calculatedAt;
    }

    public void SetScore(int matchPercent, string description)
    {
        if (Score == null)
        {
            Score = new CompatibilityScore(Id, matchPercent, description);
            return;
        }

        Score.Update(matchPercent, description);
    }

    public void ReplaceAspects(IEnumerable<CompatibilityAspect> aspects)
    {
        Aspects.Clear();
        Aspects.AddRange(aspects);
    }
}
