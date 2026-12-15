namespace AstrologyMatches.Chat.Domain;

/// <summary>
/// Переписка двух пользователей по одному мэтчу. Создаётся при первом сообщении.
/// </summary>
/// <remarks>
/// Класс называется ChatRoom, а не Chat: имя Chat совпадает с пространством имён AstrologyMatches.Chat,
/// и компилятор путал бы их. Таблица в БД — chats.
/// </remarks>
public class ChatRoom
{
    public Guid Id { get; private set; }

    /// <summary>
    /// Id мэтча из модуля Matching. Один чат на мэтч.
    /// </summary>
    public Guid MatchId { get; private set; }

    public DateTime CreatedAt { get; private set; }

    // Нужен EF Core, чтобы создавать объект при чтении из БД
    private ChatRoom()
    {
    }

    public ChatRoom(Guid matchId, DateTime now)
    {
        Id = Guid.NewGuid();
        MatchId = matchId;
        CreatedAt = now;
    }
}
