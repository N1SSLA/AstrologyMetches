using AstrologyMatches.Chat.Application;
using AutoMapper;
using Microsoft.Extensions.Logging.Abstractions;

namespace AstrologyMatches.Chat.Tests;

public class ChatMappingProfileTests
{
    [Fact]
    public void Configuration_IsValid()
    {
        var configuration = new MapperConfiguration(
            config => config.AddProfile<ChatMappingProfile>(), NullLoggerFactory.Instance);

        configuration.AssertConfigurationIsValid();
    }
}
