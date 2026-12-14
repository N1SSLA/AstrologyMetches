namespace AstrologyMatches.Profiles.Domain;

/// <summary>
/// Данные рождения пользователя, по которым считается натальная карта.
/// </summary>
public class BirthData
{
    public Guid Id { get; private set; }

    public Guid ProfileId { get; private set; }

    public DateOnly DateOfBirth { get; private set; }

    /// <summary>
    /// Время рождения. Если пользователь его скрыл или не знает, здесь null.
    /// </summary>
    public TimeOnly? TimeOfBirth { get; private set; }

    public string City { get; private set; } = string.Empty;

    /// <summary>
    /// Часовой пояс в формате IANA, например Europe/Moscow.
    /// </summary>
    public string TimeZone { get; private set; } = string.Empty;

    /// <summary>
    /// Скрывать время рождения от других пользователей.
    /// </summary>
    public bool HideBirthTime { get; private set; }

    // Нужен EF Core, чтобы создавать объект при чтении из БД
    private BirthData()
    {
    }

    public BirthData(
        Guid profileId,
        DateOnly dateOfBirth,
        TimeOnly? timeOfBirth,
        string city,
        string timeZone,
        bool hideBirthTime)
    {
        Id = Guid.NewGuid();
        ProfileId = profileId;
        DateOfBirth = dateOfBirth;
        TimeOfBirth = timeOfBirth;
        City = city;
        TimeZone = timeZone;
        HideBirthTime = hideBirthTime;
    }

    public void Update(DateOnly dateOfBirth, TimeOnly? timeOfBirth, string city, string timeZone, bool hideBirthTime)
    {
        DateOfBirth = dateOfBirth;
        TimeOfBirth = timeOfBirth;
        City = city;
        TimeZone = timeZone;
        HideBirthTime = hideBirthTime;
    }
}
