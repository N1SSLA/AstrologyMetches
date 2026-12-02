FROM ://microsoft.com AS build
WORKDIR /src

# добавить .dockerignore в корень
COPY H:/Deploy/astrometch

RUN dotnet restore backend/dotnet/Host/AstrologyMatches.Api/AstrologyMatches.Api.csproj
RUN dotnet publish backend/dotnet/Host/AstrologyMatches.Api/AstrologyMatches.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore


FROM ://microsoft.com AS final
WORKDIR /app

RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .

EXPOSE 8080
ENTRYPOINT ["dotnet", "AstrologyMatches.Api.dll"]
