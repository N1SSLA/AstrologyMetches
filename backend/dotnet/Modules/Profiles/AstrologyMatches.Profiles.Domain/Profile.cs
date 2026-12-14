namespace AstrologyMatches.Profiles.Domain;

/// <summary>
/// Анкета пользователя: имя и данные рождения. Фото хранятся отдельно в <see cref="ProfilePhoto"/>.
/// </summary>
public class Profile
{
    public Guid Id { get; private set; }

    /// <summary>
    /// Id аккаунта из модуля Users.
    /// </summary>
    public Guid UserId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public BirthData? BirthData { get; private set; }

    // Нужен EF Core, чтобы создавать объект при чтении из БД
    private Profile()
    {
    }

    public Profile(Guid userId, string name)
    {
        Id = Guid.NewGuid();
        UserId = userId;
        Name = name;
    }

    public void Rename(string name)
    {
        Name = name;
    }

    public void SetBirthData(BirthData birthData)
    {
        BirthData = birthData;
    }
}
