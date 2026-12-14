using AstrologyMatches.Astrology.Application.AstroService;
using AstrologyMatches.Astrology.Application.Dtos;

namespace AstrologyMatches.Astrology.Application;

public class AstrologyMappingProfile : AutoMapper.Profile
{
    public AstrologyMappingProfile()
    {
        CreateMap<AstroPlanetResponse, PlanetPositionDto>();
    }
}
