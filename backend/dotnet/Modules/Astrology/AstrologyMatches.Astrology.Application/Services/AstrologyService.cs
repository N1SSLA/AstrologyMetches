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

    private async Task<BirthDataContract> GetBirthDataAsync(Guid userId, CancellationToken cancellationToken)
    {
        BirthDataContract? birthData = await _profilesModuleApi.GetBirthDataAsync(userId, cancellationToken);
        if (birthData == null)
        {
            throw new NotFoundException("Данные рождения не заполнены. Сначала заполните профиль.");
        }

        return birthData;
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
