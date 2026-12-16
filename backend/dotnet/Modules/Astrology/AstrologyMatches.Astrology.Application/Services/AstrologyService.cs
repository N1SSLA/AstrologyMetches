using AstrologyMatches.Astrology.Application.AstroService;
using AstrologyMatches.Astrology.Application.Dtos;
using AstrologyMatches.Astrology.Domain;
using AstrologyMatches.Profiles.Application.Contracts;
using AstrologyMatches.Shared.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AstrologyMatches.Astrology.Application.Services;

public class AstrologyService : IAstrologyService
{
    private readonly IAstrologyDbContext _dbContext;
    private readonly IProfilesModuleApi _profilesModuleApi;
    private readonly IAstroServiceClient _astroServiceClient;
    private readonly AutoMapper.IMapper _mapper;
    private readonly ILogger<AstrologyService> _logger;

    public AstrologyService(
        IAstrologyDbContext dbContext,
        IProfilesModuleApi profilesModuleApi,
        IAstroServiceClient astroServiceClient,
        AutoMapper.IMapper mapper,
        ILogger<AstrologyService> logger)
    {
        _dbContext = dbContext;
        _profilesModuleApi = profilesModuleApi;
        _astroServiceClient = astroServiceClient;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<NatalProfileDto> GetMyNatalProfileAsync(Guid userId, CancellationToken cancellationToken)
    {
        BirthDataContract birthData = await GetBirthDataAsync(userId, cancellationToken);
        AstroBirthData astroBirthData = ToAstroBirthData(birthData);

        AstroProfileResponse response = await _astroServiceClient.GetProfileAsync(astroBirthData, cancellationToken);

        DateTime calculatedAt = DateTime.UtcNow;
        NatalChart? chart = await _dbContext.NatalCharts
            .Include(c => c.Positions)
            .FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken);

        if (chart == null)
        {
            chart = new NatalChart(
                userId,
                response.City,
                response.HasBirthTime,
                response.ElementsPercent.Fire,
                response.ElementsPercent.Earth,
                response.ElementsPercent.Air,
                response.ElementsPercent.Water,
                calculatedAt);
            _dbContext.NatalCharts.Add(chart);
        }
        else
        {
            chart.Update(
                response.City,
                response.HasBirthTime,
                response.ElementsPercent.Fire,
                response.ElementsPercent.Earth,
                response.ElementsPercent.Air,
                response.ElementsPercent.Water,
                calculatedAt);
        }

        chart.ReplacePositions(BuildPositions(chart.Id, response));
        await _dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Рассчитана натальная карта пользователя {UserId}", userId);

        return ToDto(response);
    }

    public async Task<byte[]> GetMyChartSvgAsync(Guid userId, CancellationToken cancellationToken)
    {
        BirthDataContract birthData = await GetBirthDataAsync(userId, cancellationToken);
        AstroBirthData astroBirthData = ToAstroBirthData(birthData);

        return await _astroServiceClient.GetChartSvgAsync(astroBirthData, cancellationToken);
    }

    public async Task<CityInfoDto> GetCityInfoAsync(string city, CancellationToken cancellationToken)
    {
        string normalizedCity = city.Trim();
        if (normalizedCity.Length == 0)
        {
            throw new ValidationException("Укажите город.");
        }

        AstroCityInfoResponse response = await _astroServiceClient.GetCityInfoAsync(
            normalizedCity,
            cancellationToken);

        return new CityInfoDto
        {
            City = response.City,
            Lat = response.Lat,
            Lng = response.Lng,
            TimeZone = response.TimeZone
        };
    }

    public async Task<CompatibilityDto> GetCompatibilityAsync(
        Guid userAId,
        Guid userBId,
        CancellationToken cancellationToken)
    {
        if (userAId == userBId)
        {
            throw new ValidationException("Нельзя рассчитать совместимость с самим собой.");
        }

        BirthDataContract birthDataA = await GetBirthDataAsync(userAId, cancellationToken);
        BirthDataContract birthDataB = await GetBirthDataAsync(userBId, cancellationToken);

        AstroCompatibilityResponse response = await _astroServiceClient.GetCompatibilityAsync(
            ToAstroBirthData(birthDataA),
            ToAstroBirthData(birthDataB),
            cancellationToken);

        (Guid firstUserId, Guid secondUserId) = OrderIds(userAId, userBId);
        DateTime calculatedAt = DateTime.UtcNow;

        CompatibilityReport? report = await _dbContext.CompatibilityReports
            .Include(r => r.Score)
            .Include(r => r.Aspects)
            .FirstOrDefaultAsync(
                r => r.UserAId == firstUserId && r.UserBId == secondUserId,
                cancellationToken);

        if (report == null)
        {
            report = new CompatibilityReport(firstUserId, secondUserId, calculatedAt);
            _dbContext.CompatibilityReports.Add(report);
        }
        else
        {
            report.Update(calculatedAt);
        }

        report.SetScore(response.MatchPercent, response.ScoreDescription);
        report.ReplaceAspects(response.CoreAspects.Select((aspect, position) => new CompatibilityAspect(
            report.Id,
            aspect.Title,
            aspect.Description,
            aspect.IsHarmonious,
            aspect.IsPassionSpark,
            aspect.Orb,
            position)));

        await _dbContext.SaveChangesAsync(cancellationToken);

        return ToCompatibilityDto(report);
    }

    private async Task<BirthDataContract> GetBirthDataAsync(Guid userId, CancellationToken cancellationToken)
    {
        BirthDataContract? birthData = await _profilesModuleApi.GetBirthDataAsync(userId, cancellationToken);
        if (birthData == null)
        {
            throw new NotFoundException("Данные рождения не заполнены. Сначала заполните профиль.");
        }

        return birthData;
    }

    private static (Guid FirstId, Guid SecondId) OrderIds(Guid firstId, Guid secondId)
    {
        return firstId.CompareTo(secondId) <= 0
            ? (firstId, secondId)
            : (secondId, firstId);
    }

    private static CompatibilityDto ToCompatibilityDto(CompatibilityReport report)
    {
        CompatibilityScore score = report.Score
            ?? throw new InvalidOperationException("У отчёта совместимости нет оценки.");

        return new CompatibilityDto
        {
            UserAId = report.UserAId,
            UserBId = report.UserBId,
            MatchPercent = score.MatchPercent,
            ScoreDescription = score.Description,
            CalculatedAt = report.CalculatedAt,
            Aspects = report.Aspects
                .OrderBy(aspect => aspect.Position)
                .Select(aspect => new CompatibilityAspectDto
                {
                    Title = aspect.Title,
                    Description = aspect.Description,
                    IsHarmonious = aspect.IsHarmonious,
                    IsPassionSpark = aspect.IsPassionSpark,
                    Orb = aspect.Orb
                })
                .ToList()
        };
    }

    private static AstroBirthData ToAstroBirthData(BirthDataContract birthData)
    {
        return new AstroBirthData
        {
            Name = birthData.Name,
            Year = birthData.DateOfBirth.Year,
            Month = birthData.DateOfBirth.Month,
            Day = birthData.DateOfBirth.Day,
            Hour = birthData.TimeOfBirth?.Hour,
            Minute = birthData.TimeOfBirth?.Minute,
            City = birthData.City
        };
    }

    private static List<NatalPosition> BuildPositions(Guid chartId, AstroProfileResponse response)
    {
        var planets = new (string Planet, AstroPlanetResponse? Value)[]
        {
            ("sun", response.CorePlanets.Sun),
            ("moon", response.CorePlanets.Moon),
            ("ascendant", response.CorePlanets.Ascendant),
            ("venus", response.CorePlanets.Venus),
            ("mars", response.CorePlanets.Mars)
        };

        var positions = new List<NatalPosition>();
        foreach ((string planet, AstroPlanetResponse? value) in planets)
        {
            if (value != null)
            {
                positions.Add(new NatalPosition(chartId, planet, value.Sign, value.Element));
            }
        }

        return positions;
    }

    private NatalProfileDto ToDto(AstroProfileResponse response)
    {
        return new NatalProfileDto
        {
            City = response.City,
            HasBirthTime = response.HasBirthTime,
            FirePercent = response.ElementsPercent.Fire,
            EarthPercent = response.ElementsPercent.Earth,
            AirPercent = response.ElementsPercent.Air,
            WaterPercent = response.ElementsPercent.Water,
            Sun = MapPlanet(response.CorePlanets.Sun),
            Moon = MapPlanet(response.CorePlanets.Moon),
            Ascendant = MapPlanet(response.CorePlanets.Ascendant),
            Venus = MapPlanet(response.CorePlanets.Venus),
            Mars = MapPlanet(response.CorePlanets.Mars)
        };
    }

    private PlanetPositionDto? MapPlanet(AstroPlanetResponse? planet)
    {
        return planet == null ? null : _mapper.Map<PlanetPositionDto>(planet);
    }
}
