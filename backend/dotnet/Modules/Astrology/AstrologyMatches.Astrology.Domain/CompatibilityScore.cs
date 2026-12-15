namespace AstrologyMatches.Astrology.Domain;

/// <summary>
/// Процент и текстовое описание совместимости в отчёте.
/// </summary>
public class CompatibilityScore
{
    public Guid CompatibilityReportId { get; private set; }

    public int MatchPercent { get; private set; }

    public string Description { get; private set; } = string.Empty;

    private CompatibilityScore()
    {
    }

    public CompatibilityScore(Guid compatibilityReportId, int matchPercent, string description)
    {
        CompatibilityReportId = compatibilityReportId;
        MatchPercent = matchPercent;
        Description = description;
    }

    public void Update(int matchPercent, string description)
    {
        MatchPercent = matchPercent;
        Description = description;
    }
}
