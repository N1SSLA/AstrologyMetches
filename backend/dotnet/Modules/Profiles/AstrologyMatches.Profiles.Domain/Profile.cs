namespace AstrologyMatches.Profiles.Domain;

/// <summary>
/// Анкета пользователя: имя, рассказ о себе и данные рождения. Фото хранятся отдельно в <see cref="ProfilePhoto"/>.
/// </summary>
public class Profile
{
    public Guid Id { get; private set; }

    /// <summary>
    /// Id аккаунта из модуля Users.
    /// </summary>
    public Guid UserId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string Bio { get; private set; } = string.Empty;

    public string Gender { get; private set; } = string.Empty;

    /// <summary>
    /// Интересы через запятую, например «Астрономия, кофе, походы».
    /// </summary>
    public string Interests { get; private set; } = string.Empty;

    public string LookingFor { get; private set; } = string.Empty;

    /// <summary>
    /// Город проживания. Может не совпадать с городом рождения.
    /// </summary>
    public string ResidenceCity { get; private set; } = string.Empty;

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

    public void UpdateDetails(string bio, string gender, string interests, string lookingFor, string residenceCity)
    {
        Bio = bio;
        Gender = gender;
        Interests = interests;
        LookingFor = lookingFor;
        ResidenceCity = residenceCity;
    }

    public void SetBirthData(BirthData birthData)
    {
        BirthData = birthData;
    }
}
