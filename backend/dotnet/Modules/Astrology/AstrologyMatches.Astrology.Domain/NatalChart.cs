namespace AstrologyMatches.Astrology.Domain;

/// <summary>
/// Натальная карта пользователя: баланс стихий и положения ключевых планет.
/// </summary>
public class NatalChart
{
    public Guid Id { get; private set; }

    /// <summary>
    /// Id аккаунта из модуля Users.
    /// </summary>
    public Guid UserId { get; private set; }

    public string City { get; private set; } = string.Empty;

    public bool HasBirthTime { get; private set; }

    public int FirePercent { get; private set; }

    public int EarthPercent { get; private set; }

    public int AirPercent { get; private set; }

    public int WaterPercent { get; private set; }

    public DateTime CalculatedAt { get; private set; }

    public List<NatalPosition> Positions { get; private set; } = new();

    // Нужен EF Core, чтобы создавать объект при чтении из БД
    private NatalChart()
    {
    }

    public NatalChart(
        Guid userId,
        string city,
        bool hasBirthTime,
        int firePercent,
        int earthPercent,
        int airPercent,
        int waterPercent,
        DateTime calculatedAt)
    {
        Id = Guid.NewGuid();
        UserId = userId;
        Update(city, hasBirthTime, firePercent, earthPercent, airPercent, waterPercent, calculatedAt);
    }

    public void Update(
        string city,
        bool hasBirthTime,
        int firePercent,
        int earthPercent,
        int airPercent,
        int waterPercent,
        DateTime calculatedAt)
    {
        City = city;
        HasBirthTime = hasBirthTime;
        FirePercent = firePercent;
        EarthPercent = earthPercent;
        AirPercent = airPercent;
        WaterPercent = waterPercent;
        CalculatedAt = calculatedAt;
    }

    public void ReplacePositions(IEnumerable<NatalPosition> positions)
    {
        Positions.Clear();
        Positions.AddRange(positions);
    }
}
