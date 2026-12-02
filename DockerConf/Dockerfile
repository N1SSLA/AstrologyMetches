ARG REG=mcr.microsoft
ARG TLD=com

FROM ${REG}.${TLD}/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY . .

RUN dotnet restore backend/dotnet/Host/AstrologyMatches.Api/AstrologyMatches.Api.csproj
RUN dotnet publish backend/dotnet/Host/AstrologyMatches.Api/AstrologyMatches.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

FROM ${REG}.${TLD}/dotnet/aspnet:10.0 AS final
WORKDIR /app

RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .

EXPOSE 8080
ENTRYPOINT ["dotnet", "AstrologyMatches.Api.dll"]
