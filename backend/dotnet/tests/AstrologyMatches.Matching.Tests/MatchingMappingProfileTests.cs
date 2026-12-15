using AutoMapper;
using Microsoft.Extensions.Logging.Abstractions;

namespace AstrologyMatches.Matching.Tests;

public class MatchingMappingProfileTests
{
    [Fact]
    public void Configuration_IsValid()
    {
        var configuration = new MapperConfiguration(
            config => config.AddProfile<AstrologyMatches.Matching.Application.MatchingMappingProfile>(),
            NullLoggerFactory.Instance);

        configuration.AssertConfigurationIsValid();
    }
}
