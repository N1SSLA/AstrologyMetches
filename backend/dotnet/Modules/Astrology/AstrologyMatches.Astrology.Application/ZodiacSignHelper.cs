namespace AstrologyMatches.Astrology.Application;

/// <summary>
/// Определяет солнечный знак зодиака по дате рождения.
/// </summary>
public static class ZodiacSignHelper
{
    public static ZodiacSign GetSign(DateOnly dateOfBirth)
    {
        int monthDay = dateOfBirth.Month * 100 + dateOfBirth.Day;

        return monthDay switch
        {
            >= 321 and <= 419 => ZodiacSign.Aries,
            >= 420 and <= 520 => ZodiacSign.Taurus,
            >= 521 and <= 620 => ZodiacSign.Gemini,
            >= 621 and <= 722 => ZodiacSign.Cancer,
            >= 723 and <= 822 => ZodiacSign.Leo,
            >= 823 and <= 922 => ZodiacSign.Virgo,
            >= 923 and <= 1022 => ZodiacSign.Libra,
            >= 1023 and <= 1121 => ZodiacSign.Scorpio,
            >= 1122 and <= 1221 => ZodiacSign.Sagittarius,
            >= 1222 or <= 119 => ZodiacSign.Capricorn,
            >= 120 and <= 218 => ZodiacSign.Aquarius,
            _ => ZodiacSign.Pisces
        };
    }

    public static string GetRussianName(ZodiacSign sign)
    {
        return sign switch
        {
            ZodiacSign.Aries => "Овен",
            ZodiacSign.Taurus => "Телец",
            ZodiacSign.Gemini => "Близнецы",
            ZodiacSign.Cancer => "Рак",
            ZodiacSign.Leo => "Лев",
            ZodiacSign.Virgo => "Дева",
            ZodiacSign.Libra => "Весы",
            ZodiacSign.Scorpio => "Скорпион",
            ZodiacSign.Sagittarius => "Стрелец",
            ZodiacSign.Capricorn => "Козерог",
            ZodiacSign.Aquarius => "Водолей",
            _ => "Рыбы"
        };
    }
}
