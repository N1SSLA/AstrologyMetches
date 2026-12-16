using AstrologyMatches.Astrology.Application.Contracts;
using AstrologyMatches.Astrology.Application.Services;
using AstrologyMatches.Astrology.Domain;
using AstrologyMatches.Astrology.Infrastructure;
using AstrologyMatches.Astrology.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace AstrologyMatches.Astrology.Tests;

public class AstrologyModuleApiTests
{
    private readonly AstrologyDbContext _dbContext;
    private readonly AstrologyModuleApi _moduleApi;

    public AstrologyModuleApiTests()
    {
        var options = new DbContextOptionsBuilder<AstrologyDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _dbContext = new AstrologyDbContext(options);
        _moduleApi = new AstrologyModuleApi(
            new Mock<IAstrologyService>().Object,
            _dbContext);
    }

    [Fact]
    public async Task GetSavedCompatibilitiesAsync_ReturnsScoreAndOrderedAspects()
    {
        Guid userId = Guid.NewGuid();
        Guid partnerUserId = Guid.NewGuid();
        CompatibilityReport report = await AddReportAsync(userId, partnerUserId, new DateTime(2026, 1, 2));
        report.ReplaceAspects(new[]
        {
            new CompatibilityAspect(report.Id, "Второй", "Описание", false, true, 1.5, 1),
            new CompatibilityAspect(report.Id, "Первый", "Описание", true, false, 2.0, 0)
        });
        await _dbContext.SaveChangesAsync();

        IReadOnlyDictionary<Guid, SavedCompatibilityContract> result =
            await _moduleApi.GetSavedCompatibilitiesAsync(userId, new[] { partnerUserId }, CancellationToken.None);

        SavedCompatibilityContract saved = result[partnerUserId];
        Assert.Equal(84, saved.MatchPercent);
        Assert.Equal("Гармоничный союз", saved.Description);
        Assert.Equal(new[] { "Первый", "Второй" }, saved.Aspects.Select(aspect => aspect.Title).ToArray());
    }

    [Fact]
    public async Task GetSavedCompatibilitiesAsync_ReportOlderThanNatalChart_IsSkipped()
    {
        Guid userId = Guid.NewGuid();
        Guid partnerUserId = Guid.NewGuid();
        await AddReportAsync(userId, partnerUserId, new DateTime(2026, 1, 1));
        _dbContext.NatalCharts.Add(new NatalChart(
            partnerUserId,
            "Москва",
            true,
            25,
            25,
            25,
            25,
            new DateTime(2026, 1, 2)));
        await _dbContext.SaveChangesAsync();

        IReadOnlyDictionary<Guid, SavedCompatibilityContract> result =
            await _moduleApi.GetSavedCompatibilitiesAsync(userId, new[] { partnerUserId }, CancellationToken.None);

        Assert.Empty(result);
    }

    private async Task<CompatibilityReport> AddReportAsync(Guid userId, Guid partnerUserId, DateTime calculatedAt)
    {
        var report = new CompatibilityReport(userId, partnerUserId, calculatedAt);
        report.SetScore(84, "Гармоничный союз");
        _dbContext.CompatibilityReports.Add(report);
        await _dbContext.SaveChangesAsync();
        return report;
    }
}
