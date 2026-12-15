namespace AstrologyMatches.Astrology.Domain;

/// <summary>
/// Аспект, который повлиял на совместимость пары.
/// </summary>
public class CompatibilityAspect
{
    public Guid Id { get; private set; }

    public Guid CompatibilityReportId { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string Description { get; private set; } = string.Empty;

    public bool IsHarmonious { get; private set; }

    public bool IsPassionSpark { get; private set; }

    public double Orb { get; private set; }

    public int Position { get; private set; }

    private CompatibilityAspect()
    {
    }

    public CompatibilityAspect(
        Guid compatibilityReportId,
        string title,
        string description,
        bool isHarmonious,
        bool isPassionSpark,
        double orb,
        int position)
    {
        Id = Guid.NewGuid();
        CompatibilityReportId = compatibilityReportId;
        Title = title;
        Description = description;
        IsHarmonious = isHarmonious;
        IsPassionSpark = isPassionSpark;
        Orb = orb;
        Position = position;
    }
}
