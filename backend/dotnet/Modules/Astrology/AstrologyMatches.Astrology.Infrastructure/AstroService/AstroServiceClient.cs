using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AstrologyMatches.Astrology.Application.AstroService;
using AstrologyMatches.Shared.Exceptions;

namespace AstrologyMatches.Astrology.Infrastructure.AstroService;

public class AstroServiceClient : IAstroServiceClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _httpClient;

    public AstroServiceClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<AstroProfileResponse> GetProfileAsync(
        AstroBirthData birthData,
        CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _httpClient.PostAsJsonAsync(
            "profile", birthData, JsonOptions, cancellationToken);

        await EnsureSuccessAsync(response, cancellationToken);

        AstroProfileResponse? result = await response.Content
            .ReadFromJsonAsync<AstroProfileResponse>(JsonOptions, cancellationToken);
        if (result == null)
        {
            throw new InvalidOperationException("AstroService вернул пустой ответ на расчёт профиля.");
        }

        return result;
    }

    public async Task<byte[]> GetChartSvgAsync(AstroBirthData birthData, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _httpClient.PostAsJsonAsync(
            "chart", birthData, JsonOptions, cancellationToken);

        await EnsureSuccessAsync(response, cancellationToken);

        return await response.Content.ReadAsByteArrayAsync(cancellationToken);
    }

    public async Task<AstroCityInfoResponse> GetCityInfoAsync(
        string city,
        CancellationToken cancellationToken)
    {
        string url = "city-info?city=" + Uri.EscapeDataString(city);

        using HttpResponseMessage response = await _httpClient.GetAsync(url, cancellationToken);

        await EnsureSuccessAsync(response, cancellationToken);

        AstroCityInfoResponse? result = await response.Content
            .ReadFromJsonAsync<AstroCityInfoResponse>(JsonOptions, cancellationToken);
        if (result == null)
        {
            throw new InvalidOperationException("AstroService вернул пустой ответ на поиск города.");
        }

        return result;
    }

    public async Task<AstroCompatibilityResponse> GetCompatibilityAsync(
        AstroBirthData userA,
        AstroBirthData userB,
        CancellationToken cancellationToken)
    {
        var request = new AstroCompatibilityRequest { UserA = userA, UserB = userB };

        using HttpResponseMessage response = await _httpClient.PostAsJsonAsync(
            "compatibility", request, JsonOptions, cancellationToken);

        await EnsureSuccessAsync(response, cancellationToken);

        AstroCompatibilityResponse? result = await response.Content
            .ReadFromJsonAsync<AstroCompatibilityResponse>(JsonOptions, cancellationToken);
        if (result == null)
        {
            throw new InvalidOperationException("AstroService вернул пустой ответ на расчёт совместимости.");
        }

        return result;
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        // 400 и 422 у AstroService означают неверные данные рождения (например, город не найден)
        if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.UnprocessableEntity)
        {
            throw new ValidationException("AstroService не смог выполнить расчёт: проверьте город и дату рождения.");
        }

        throw new HttpRequestException(
            $"AstroService вернул ошибку {(int)response.StatusCode} ({response.StatusCode}).");
    }
}
