using AstrologyMatches.Api.Extensions;
using AstrologyMatches.Api.Middleware;
using AstrologyMatches.Astrology.Infrastructure;
using AstrologyMatches.Chat.Infrastructure;
using AstrologyMatches.Chat.Infrastructure.Hubs;
using AstrologyMatches.Notifications.Infrastructure;
using AstrologyMatches.Notifications.Infrastructure.Hubs;
using AstrologyMatches.Matching.Infrastructure;
using AstrologyMatches.Profiles.Infrastructure;
using AstrologyMatches.Users.Infrastructure;
using Microsoft.AspNetCore.SignalR;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers(options =>
{
    // По правилам проекта действия называются с суффиксом Async. Без этой настройки MVC отрезает суффикс,
    // и CreatedAtAction(nameof(GetMeAsync), ...) не находит действие
    options.SuppressAsyncSuffixInActionNames = false;
});
builder.Services.AddHealthChecks();
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddSwaggerWithJwt();

// Ключ лицензии AutoMapper задаём один раз здесь, а профили маппинга добавляет каждый модуль у себя
builder.Services.AddAutoMapper(config => config.LicenseKey = builder.Configuration["AutoMapper:LicenseKey"]);

builder.Services.AddUsersModule(builder.Configuration);
builder.Services.AddProfilesModule(builder.Configuration);
builder.Services.AddAstrologyModule(builder.Configuration);
builder.Services.AddNotificationsModule(builder.Configuration);
builder.Services.AddMatchingModule(builder.Configuration);
builder.Services.AddChatModule(builder.Configuration);

// Общий для всех хабов: SignalR узнаёт пользователя по claim «sub», и работает Clients.User(userId)
builder.Services.AddSingleton<IUserIdProvider, SubClaimUserIdProvider>();

// Статический фронтенд открыт с другого адреса, поэтому в разработке разрешаем кросс-доменные запросы
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddCors(options => options.AddPolicy("Frontend", policy => policy
        .AllowAnyOrigin()
        .AllowAnyHeader()
        .AllowAnyMethod()));
}

var app = builder.Build();

// Первым в конвейере, чтобы ловить исключения из всего, что идёт после него
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

if (app.Environment.IsDevelopment())
{
    app.UseCors("Frontend");
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<ChatHub>("/hubs/chat");
app.MapHub<NotificationsHub>("/hubs/notifications");
app.MapHealthChecks("/health");

app.Run();
