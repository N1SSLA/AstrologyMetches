FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS build
WORKDIR /src

# Значения нужны только на время design-time сборки миграций, в образ не попадают.
ENV Jwt__Key=build-only-key-at-least-32-characters-long \
    ConnectionStrings__Database=Host=postgres;Port=5432;Database=astrology_matches;Username=postgres;Password=postgres \
    Minio__AccessKey=minioadmin \
    Minio__SecretKey=minioadmin \
    AstroService__BaseUrl=http://localhost:8000

COPY . .

RUN dotnet restore backend/dotnet/Host/AstrologyMatches.Api/AstrologyMatches.Api.csproj
RUN dotnet publish backend/dotnet/Host/AstrologyMatches.Api/AstrologyMatches.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

# Самодостаточные бандлы миграций: выполняются отдельным сервисом migrate.
RUN dotnet tool restore
RUN mkdir -p /bundles \
    && dotnet ef migrations bundle \
        --context UsersDbContext \
        --project backend/dotnet/Modules/Users/AstrologyMatches.Users.Infrastructure \
        --startup-project backend/dotnet/Host/AstrologyMatches.Api \
        --configuration Release \
        --output /bundles/users \
    && dotnet ef migrations bundle \
        --context ProfilesDbContext \
        --project backend/dotnet/Modules/Profiles/AstrologyMatches.Profiles.Infrastructure \
        --startup-project backend/dotnet/Host/AstrologyMatches.Api \
        --configuration Release \
        --output /bundles/profiles \
    && dotnet ef migrations bundle \
        --context AstrologyDbContext \
        --project backend/dotnet/Modules/Astrology/AstrologyMatches.Astrology.Infrastructure \
        --startup-project backend/dotnet/Host/AstrologyMatches.Api \
        --configuration Release \
        --output /bundles/astrology \
    && dotnet ef migrations bundle \
        --context MatchingDbContext \
        --project backend/dotnet/Modules/Matching/AstrologyMatches.Matching.Infrastructure \
        --startup-project backend/dotnet/Host/AstrologyMatches.Api \
        --configuration Release \
        --output /bundles/matching \
    && dotnet ef migrations bundle \
        --context ChatDbContext \
        --project backend/dotnet/Modules/Chat/AstrologyMatches.Chat.Infrastructure \
        --startup-project backend/dotnet/Host/AstrologyMatches.Api \
        --configuration Release \
        --output /bundles/chat \
    && dotnet ef migrations bundle \
        --context NotificationsDbContext \
        --project backend/dotnet/Modules/Notifications/AstrologyMatches.Notifications.Infrastructure \
        --startup-project backend/dotnet/Host/AstrologyMatches.Api \
        --configuration Release \
        --output /bundles/notifications

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16 AS final
WORKDIR /app

# curl нужен compose healthcheck'у API.
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .
COPY --from=build /bundles /app/bundles
COPY DockerConf/migrate.sh /app/migrate.sh
RUN chmod +x /app/migrate.sh

EXPOSE 8080
ENTRYPOINT ["dotnet", "AstrologyMatches.Api.dll"]
