using AstrologyMatches.Astrology.Application;
using AutoMapper;
using Microsoft.Extensions.Logging.Abstractions;

namespace AstrologyMatches.Astrology.Tests;

public class AstrologyMappingProfileTests
{
    [Fact]
    public void Configuration_IsValid()
    {
        var configuration = new MapperConfiguration(
            config => config.AddProfile<AstrologyMappingProfile>(), NullLoggerFactory.Instance);

        configuration.AssertConfigurationIsValid();
    }
}
