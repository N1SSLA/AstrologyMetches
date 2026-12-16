using AstrologyMatches.Astrology.Application;
using AstrologyMatches.Astrology.Application.AstroService;
using AstrologyMatches.Astrology.Application.Dtos;
using AstrologyMatches.Astrology.Application.Services;
using AstrologyMatches.Astrology.Domain;
using AstrologyMatches.Astrology.Infrastructure.Persistence;
using AstrologyMatches.Profiles.Application.Contracts;
using AstrologyMatches.Shared.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace AstrologyMatches.Astrology.Tests;

public class AstrologyServiceTests
{
    private readonly Guid _userId = Guid.NewGuid();

    // Каждый тест получает свою пустую БД в памяти, поэтому тесты не влияют друг на друга
    private readonly AstrologyDbContext _dbContext;
    private readonly Mock<IProfilesModuleApi> _profilesApi = new();
    private readonly Mock<IAstroServiceClient> _astroClient = new();
    private readonly AstrologyService _service;

    public AstrologyServiceTests()
    {
        var options = new DbContextOptionsBuilder<AstrologyDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _dbContext = new AstrologyDbContext(options);

        var mapperConfiguration = new AutoMapper.MapperConfiguration(
            config => config.AddProfile<AstrologyMappingProfile>(), NullLoggerFactory.Instance);

        _service = new AstrologyService(
            _dbContext,
            _profilesApi.Object,
            _astroClient.Object,
            mapperConfiguration.CreateMapper(),
            NullLogger<AstrologyService>.Instance);
    }

    [Fact]
    public async Task GetMyNatalProfileAsync_SavesChartAndReturnsPlanets()
    {
        _profilesApi
            .Setup(api => api.GetBirthDataAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateBirthData());
        _astroClient
            .Setup(client => client.GetProfileAsync(It.IsAny<AstroBirthData>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateResponse());

        NatalProfileDto result = await _service.GetMyNatalProfileAsync(_userId, CancellationToken.None);

        Assert.Equal("Leo", result.Sun!.Sign);
        Assert.Equal("Libra", result.Ascendant!.Sign);
        Assert.Equal(50, result.WaterPercent);

        NatalChart chart = await _dbContext.NatalCharts.Include(c => c.Positions).SingleAsync();
        Assert.Equal(_userId, chart.UserId);
        Assert.Equal(5, chart.Positions.Count);
        Assert.Contains(chart.Positions, p => p.Planet == "sun" && p.Sign == "Leo");
    }

    [Fact]
    public async Task GetMyNatalProfileAsync_SecondCall_UpdatesSingleChart()
    {
        _profilesApi
            .Setup(api => api.GetBirthDataAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateBirthData());
        _astroClient
            .Setup(client => client.GetProfileAsync(It.IsAny<AstroBirthData>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateResponse());

        await _service.GetMyNatalProfileAsync(_userId, CancellationToken.None);
        await _service.GetMyNatalProfileAsync(_userId, CancellationToken.None);

        NatalChart chart = await _dbContext.NatalCharts.Include(c => c.Positions).SingleAsync();
        Assert.Equal(5, chart.Positions.Count);
    }

    [Fact]
    public async Task GetMyNatalProfileAsync_WithoutBirthData_ThrowsNotFoundException()
    {
        _profilesApi
            .Setup(api => api.GetBirthDataAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((BirthDataContract?)null);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.GetMyNatalProfileAsync(_userId, CancellationToken.None));
    }

    [Fact]
    public async Task GetMyChartSvgAsync_ReturnsSvgFromClient()
    {
        _profilesApi
            .Setup(api => api.GetBirthDataAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateBirthData());
        byte[] expected = "<svg></svg>"u8.ToArray();
        _astroClient
            .Setup(client => client.GetChartSvgAsync(It.IsAny<AstroBirthData>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        byte[] result = await _service.GetMyChartSvgAsync(_userId, CancellationToken.None);

        Assert.Equal(expected, result);
    }

    [Fact]
    public async Task GetCompatibilityAsync_SavesReportWithScoreAndAspects()
    {
        Guid otherUserId = Guid.NewGuid();
        SetupCompatibilityMocks(otherUserId);

        CompatibilityDto result = await _service.GetCompatibilityAsync(_userId, otherUserId, CancellationToken.None);

        Assert.Equal(84, result.MatchPercent);
        Assert.Equal("Гармоничный союз", result.ScoreDescription);
        Assert.Equal(2, result.Aspects.Count);
        Assert.Equal("Луна в трине", result.Aspects[0].Title);

        CompatibilityReport report = await _dbContext.CompatibilityReports
            .Include(item => item.Score)
            .Include(item => item.Aspects)
            .SingleAsync();
        Assert.Equal(2, report.Aspects.Count);
        Assert.Equal(84, report.Score!.MatchPercent);
    }

    [Fact]
    public async Task GetCompatibilityAsync_ReverseOrder_UpdatesSingleReport()
    {
        Guid otherUserId = Guid.NewGuid();
        SetupCompatibilityMocks(otherUserId);

        await _service.GetCompatibilityAsync(_userId, otherUserId, CancellationToken.None);
        await _service.GetCompatibilityAsync(otherUserId, _userId, CancellationToken.None);

        CompatibilityReport report = await _dbContext.CompatibilityReports
            .Include(item => item.Aspects)
            .SingleAsync();
        Assert.Equal(2, report.Aspects.Count);
    }

    [Fact]
    public async Task GetCityInfoAsync_ReturnsTimeZoneFromClient()
    {
        _astroClient
            .Setup(client => client.GetCityInfoAsync("Пермь", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AstroCityInfoResponse
            {
                City = "Пермь",
                Lat = 58.0105,
                Lng = 56.2502,
                TimeZone = "Asia/Yekaterinburg"
            });

        CityInfoDto result = await _service.GetCityInfoAsync(" Пермь ", CancellationToken.None);

        Assert.Equal("Пермь", result.City);
        Assert.Equal("Asia/Yekaterinburg", result.TimeZone);
    }

    [Fact]
    public async Task GetCityInfoAsync_EmptyCity_ThrowsValidationException()
    {
        await Assert.ThrowsAsync<ValidationException>(() =>
            _service.GetCityInfoAsync("   ", CancellationToken.None));
    }

    [Fact]
    public async Task GetCompatibilityAsync_WithSelf_ThrowsValidationException()
    {
        await Assert.ThrowsAsync<ValidationException>(() =>
            _service.GetCompatibilityAsync(_userId, _userId, CancellationToken.None));
    }

    private void SetupCompatibilityMocks(Guid otherUserId)
    {
        _profilesApi
            .Setup(api => api.GetBirthDataAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateBirthData());
        _profilesApi
            .Setup(api => api.GetBirthDataAsync(otherUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateBirthData());
        _astroClient
            .Setup(client => client.GetCompatibilityAsync(
                It.IsAny<AstroBirthData>(),
                It.IsAny<AstroBirthData>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateCompatibilityResponse());
    }

    private static AstroCompatibilityResponse CreateCompatibilityResponse()
    {
        return new AstroCompatibilityResponse
        {
            UserA = "A",
            UserB = "B",
            MatchPercent = 84,
            ScoreDescription = "Гармоничный союз",
            CoreAspects = new List<AstroAspectResponse>
            {
                new()
                {
                    Title = "Луна в трине",
                    Description = "Эмоциональная связь",
                    IsHarmonious = true,
                    Orb = 2.4
                },
                new()
                {
                    Title = "Венера в квадрате",
                    Description = "Искра и напряжение",
                    IsPassionSpark = true,
                    Orb = 1.1
                }
            }
        };
    }

    private static BirthDataContract CreateBirthData()
    {
        return new BirthDataContract
        {
            Name = "Юлия",
            DateOfBirth = new DateOnly(1997, 8, 12),
            TimeOfBirth = new TimeOnly(14, 30),
            City = "Пермь",
            TimeZone = "Asia/Yekaterinburg",
            HideBirthTime = false
        };
    }

    private static AstroProfileResponse CreateResponse()
    {
        return new AstroProfileResponse
        {
            Name = "Юлия",
            City = "Пермь",
            HasBirthTime = true,
            ElementsPercent = new AstroElementsResponse { Fire = 50, Water = 50 },
            CorePlanets = new AstroCorePlanetsResponse
            {
                Sun = new AstroPlanetResponse { Sign = "Leo", Element = "Fire" },
                Moon = new AstroPlanetResponse { Sign = "Pisces", Element = "Water" },
                Ascendant = new AstroPlanetResponse { Sign = "Libra", Element = "Air" },
                Venus = new AstroPlanetResponse { Sign = "Virgo", Element = "Earth" },
                Mars = new AstroPlanetResponse { Sign = "Scorpio", Element = "Water" }
            }
        };
    }
}
