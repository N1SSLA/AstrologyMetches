using AstrologyMatches.Matching.Infrastructure.BackgroundJobs;

namespace AstrologyMatches.Matching.Tests;

public class DateRecommendationJobTests
{
    private static readonly DateOnly Today = new(2026, 12, 15);

    [Fact]
    public void ShouldRun_BeforeRunHour_ReturnsFalse()
    {
        var nowUtc = new DateTime(2026, 12, 15, DateRecommendationJob.RunHourUtc - 1, 59, 0, DateTimeKind.Utc);

        Assert.False(DateRecommendationJob.ShouldRun(nowUtc, lastRunDate: null));
    }

    [Fact]
    public void ShouldRun_AfterRunHourAndNotRunToday_ReturnsTrue()
    {
        var nowUtc = new DateTime(2026, 12, 15, DateRecommendationJob.RunHourUtc, 0, 0, DateTimeKind.Utc);

        Assert.True(DateRecommendationJob.ShouldRun(nowUtc, lastRunDate: Today.AddDays(-1)));
    }

    [Fact]
    public void ShouldRun_AlreadyRunToday_ReturnsFalse()
    {
        var nowUtc = new DateTime(2026, 12, 15, 23, 0, 0, DateTimeKind.Utc);

        Assert.False(DateRecommendationJob.ShouldRun(nowUtc, lastRunDate: Today));
    }
}
