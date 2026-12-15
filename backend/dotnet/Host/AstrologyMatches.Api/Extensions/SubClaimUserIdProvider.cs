using AstrologyMatches.Shared.Authentication;
using Microsoft.AspNetCore.SignalR;

namespace AstrologyMatches.Api.Extensions;

/// <summary>
/// Говорит SignalR, какой пользователь стоит за подключением, чтобы работал Clients.User(userId).
/// По умолчанию SignalR берёт claim NameIdentifier, а в нашем JWT Id пользователя лежит в «sub».
/// </summary>
public class SubClaimUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection)
    {
        return connection.User?.FindFirst(ClaimsPrincipalExtensions.UserIdClaimType)?.Value;
    }
}
