using AstrologyMatches.Matching.Application;
using AstrologyMatches.Matching.Application.Contracts;
using AstrologyMatches.Matching.Application.Services;
using AstrologyMatches.Matching.Infrastructure.BackgroundJobs;
using AstrologyMatches.Matching.Infrastructure.Contracts;
using AstrologyMatches.Matching.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AstrologyMatches.Matching.Infrastructure;

public static class MatchingModule
{
    /// <summary>
    /// Регистрирует всё, что нужно модулю Matching: DbContext, сервисы, фоновую рассылку рекомендаций и маппинг.
    /// </summary>
    public static IServiceCollection AddMatchingModule(this IServiceCollection services, IConfiguration configuration)
    {
        string connectionString = configuration.GetConnectionString("Database")
            ?? throw new InvalidOperationException(
                "Не задана строка подключения ConnectionStrings:Database. Задайте её через dotnet user-secrets.");

        services.AddDbContext<MatchingDbContext>(options => options
            // У каждого модуля своя таблица истории миграций в своей схеме, чтобы миграции модулей не мешали друг другу
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", MatchingDbContext.SchemaName))
            .UseSnakeCaseNamingConvention());
        services.AddScoped<IMatchingDbContext>(provider => provider.GetRequiredService<MatchingDbContext>());

        services.AddScoped<IMatchingService, MatchingService>();
        services.AddScoped<IMatchingModuleApi, MatchingModuleApi>();
        services.AddScoped<IDateRecommendationService, DateRecommendationService>();
        services.AddHostedService<DateRecommendationJob>();

        services.AddAutoMapper(config => config.AddProfile<MatchingMappingProfile>());

        return services;
    }
}
