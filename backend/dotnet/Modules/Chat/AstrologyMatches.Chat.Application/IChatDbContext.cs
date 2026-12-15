using AstrologyMatches.Chat.Domain;
using Microsoft.EntityFrameworkCore;

namespace AstrologyMatches.Chat.Application;

/// <summary>
/// Доступ к таблицам модуля Chat. Реализуется в Infrastructure (ChatDbContext).
/// </summary>
public interface IChatDbContext
{
    DbSet<ChatRoom> ChatRooms { get; }

    DbSet<Message> Messages { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
