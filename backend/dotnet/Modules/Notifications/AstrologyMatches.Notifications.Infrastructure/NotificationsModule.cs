using AstrologyMatches.Notifications.Application;
using AstrologyMatches.Notifications.Application.Contracts;
using AstrologyMatches.Notifications.Application.Services;
using AstrologyMatches.Notifications.Infrastructure.Contracts;
using AstrologyMatches.Notifications.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AstrologyMatches.Notifications.Infrastructure;

public static class NotificationsModule
{
    /// <summary>
    /// Регистрирует всё, что нужно модулю Notifications: DbContext, сервис, публичный API для других модулей, SignalR и маппинг.
    /// Сам хаб подключает Host: app.MapHub&lt;NotificationsHub&gt;("/hubs/notifications").
    /// </summary>
    public static IServiceCollection AddNotificationsModule(this IServiceCollection services, IConfiguration configuration)
    {
        string connectionString = configuration.GetConnectionString("Database")
            ?? throw new InvalidOperationException(
                "Не задана строка подключения ConnectionStrings:Database. Задайте её через dotnet user-secrets.");

        services.AddDbContext<NotificationsDbContext>(options => options
            // У каждого модуля своя таблица истории миграций в своей схеме, чтобы миграции модулей не мешали друг другу
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", NotificationsDbContext.SchemaName))
            .UseSnakeCaseNamingConvention());
        services.AddScoped<INotificationsDbContext>(provider => provider.GetRequiredService<NotificationsDbContext>());

        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<INotificationsModuleApi, NotificationsModuleApi>();

        services.AddSignalR();

        services.AddAutoMapper(config => config.AddProfile<NotificationsMappingProfile>());

        return services;
    }
}
