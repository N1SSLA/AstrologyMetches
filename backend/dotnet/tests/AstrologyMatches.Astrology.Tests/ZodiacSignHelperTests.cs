using AstrologyMatches.Astrology.Application;

namespace AstrologyMatches.Astrology.Tests;

public class ZodiacSignHelperTests
{
    [Theory]
    [InlineData(1990, 3, 21, ZodiacSign.Aries)]
    [InlineData(1990, 4, 19, ZodiacSign.Aries)]
    [InlineData(1990, 4, 20, ZodiacSign.Taurus)]
    [InlineData(1990, 5, 21, ZodiacSign.Gemini)]
    [InlineData(1990, 6, 21, ZodiacSign.Cancer)]
    [InlineData(1990, 7, 23, ZodiacSign.Leo)]
    [InlineData(1990, 8, 23, ZodiacSign.Virgo)]
    [InlineData(1990, 9, 23, ZodiacSign.Libra)]
    [InlineData(1990, 10, 23, ZodiacSign.Scorpio)]
    [InlineData(1990, 11, 22, ZodiacSign.Sagittarius)]
    [InlineData(1990, 12, 22, ZodiacSign.Capricorn)]
    [InlineData(1990, 1, 19, ZodiacSign.Capricorn)]
    [InlineData(1990, 1, 20, ZodiacSign.Aquarius)]
    [InlineData(1990, 2, 18, ZodiacSign.Aquarius)]
    [InlineData(1990, 2, 19, ZodiacSign.Pisces)]
    public void GetSign_ReturnsExpectedSign(int year, int month, int day, ZodiacSign expected)
    {
        ZodiacSign result = ZodiacSignHelper.GetSign(new DateOnly(year, month, day));

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(ZodiacSign.Aries, "Овен")]
    [InlineData(ZodiacSign.Scorpio, "Скорпион")]
    [InlineData(ZodiacSign.Pisces, "Рыбы")]
    public void GetRussianName_ReturnsRussianName(ZodiacSign sign, string expected)
    {
        Assert.Equal(expected, ZodiacSignHelper.GetRussianName(sign));
    }
}
