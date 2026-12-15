using AstrologyMatches.Astrology.Application;
using AstrologyMatches.Astrology.Application.AstroService;
using AstrologyMatches.Astrology.Application.Contracts;
using AstrologyMatches.Astrology.Application.Services;
using AstrologyMatches.Astrology.Infrastructure.AstroService;
using AstrologyMatches.Astrology.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AstrologyMatches.Astrology.Infrastructure;

public static class AstrologyModule
{
    /// <summary>
    /// Регистрирует всё, что нужно модулю Astrology: DbContext, клиент AstroService, сервисы и маппинг.
    /// </summary>
    public static IServiceCollection AddAstrologyModule(this IServiceCollection services, IConfiguration configuration)
    {
        string connectionString = configuration.GetConnectionString("Database")
            ?? throw new InvalidOperationException(
                "Не задана строка подключения ConnectionStrings:Database. Задайте её через dotnet user-secrets.");

        services.AddDbContext<AstrologyDbContext>(options => options
            // У каждого модуля своя таблица истории миграций в своей схеме, чтобы миграции модулей не мешали друг другу
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", AstrologyDbContext.SchemaName))
            .UseSnakeCaseNamingConvention());
        services.AddScoped<IAstrologyDbContext>(provider => provider.GetRequiredService<AstrologyDbContext>());

        AddAstroServiceClient(services, configuration);

        services.AddScoped<IAstrologyService, AstrologyService>();
        services.AddScoped<IAstrologyModuleApi, AstrologyModuleApi>();

        services.AddAutoMapper(config => config.AddProfile<AstrologyMappingProfile>());

        return services;
    }

    private static void AddAstroServiceClient(IServiceCollection services, IConfiguration configuration)
    {
        string? baseUrl = configuration["AstroService:BaseUrl"];
        if (string.IsNullOrEmpty(baseUrl))
        {
            throw new InvalidOperationException(
                "Не задан адрес AstroService (AstroService:BaseUrl) в appsettings.json.");
        }

        services.AddHttpClient<IAstroServiceClient, AstroServiceClient>(client =>
        {
            // Завершающий слэш нужен, чтобы относительные пути profile и chart добавлялись к базовому адресу
            client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
        });
    }
}
