namespace AstrologyMatches.Astrology.Domain;

/// <summary>
/// Положение планеты в натальной карте: знак зодиака и стихия.
/// </summary>
public class NatalPosition
{
    public Guid Id { get; private set; }

    public Guid NatalChartId { get; private set; }

    /// <summary>
    /// Ключ планеты из AstroService: sun, moon, ascendant, venus, mars.
    /// </summary>
    public string Planet { get; private set; } = string.Empty;

    /// <summary>
    /// Код знака зодиака из AstroService, например Leo.
    /// </summary>
    public string Sign { get; private set; } = string.Empty;

    /// <summary>
    /// Стихия из AstroService: Fire, Earth, Air, Water.
    /// </summary>
    public string Element { get; private set; } = string.Empty;

    // Нужен EF Core, чтобы создавать объект при чтении из БД
    private NatalPosition()
    {
    }

    public NatalPosition(Guid natalChartId, string planet, string sign, string element)
    {
        Id = Guid.NewGuid();
        NatalChartId = natalChartId;
        Planet = planet;
        Sign = sign;
        Element = element;
    }
}
