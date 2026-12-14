using System.ComponentModel.DataAnnotations;

namespace AstrologyMatches.Profiles.Application.Dtos;

/// <summary>
/// Запрос на сохранение анкеты и данных рождения текущего пользователя.
/// </summary>
public record UpdateProfileRequest
{
    [Required(ErrorMessage = "Укажите имя.")]
    [MaxLength(100)]
    public string Name { get; init; } = string.Empty;

    [Required(ErrorMessage = "Укажите дату рождения.")]
    public DateOnly DateOfBirth { get; init; }

    public TimeOnly? TimeOfBirth { get; init; }

    [Required(ErrorMessage = "Укажите город рождения.")]
    [MaxLength(100)]
    public string City { get; init; } = string.Empty;

    [Required(ErrorMessage = "Укажите часовой пояс.")]
    [MaxLength(100)]
    public string TimeZone { get; init; } = string.Empty;

    public bool HideBirthTime { get; init; }
}
