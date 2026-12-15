using AstrologyMatches.Chat.Application;
using AstrologyMatches.Chat.Application.Services;
using AstrologyMatches.Chat.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AstrologyMatches.Chat.Infrastructure;

public static class ChatModule
{
    /// <summary>
    /// Регистрирует всё, что нужно модулю Chat: DbContext, сервис, SignalR и маппинг.
    /// Сам хаб подключает Host: app.MapHub&lt;ChatHub&gt;("/hubs/chat").
    /// </summary>
    public static IServiceCollection AddChatModule(this IServiceCollection services, IConfiguration configuration)
    {
        string connectionString = configuration.GetConnectionString("Database")
            ?? throw new InvalidOperationException(
                "Не задана строка подключения ConnectionStrings:Database. Задайте её через dotnet user-secrets.");

        services.AddDbContext<ChatDbContext>(options => options
            // У каждого модуля своя таблица истории миграций в своей схеме, чтобы миграции модулей не мешали друг другу
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", ChatDbContext.SchemaName))
            .UseSnakeCaseNamingConvention());
        services.AddScoped<IChatDbContext>(provider => provider.GetRequiredService<ChatDbContext>());

        services.AddScoped<IChatService, ChatService>();

        services.AddSignalR();

        services.AddAutoMapper(config => config.AddProfile<ChatMappingProfile>());

        return services;
    }
}
