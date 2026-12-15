using AstrologyMatches.Chat.Domain;
using AstrologyMatches.Shared.Exceptions;

namespace AstrologyMatches.Chat.Tests;

public class MessageTests
{
    [Fact]
    public void Constructor_WhitespaceBody_ThrowsValidationException()
    {
        Assert.Throws<ValidationException>(() => new Message(Guid.NewGuid(), Guid.NewGuid(), "   ", DateTime.UtcNow));
    }

    [Fact]
    public void Constructor_TooLongBody_ThrowsValidationException()
    {
        string tooLongBody = new('a', Message.MaxBodyLength + 1);

        Assert.Throws<ValidationException>(() => new Message(Guid.NewGuid(), Guid.NewGuid(), tooLongBody, DateTime.UtcNow));
    }

    [Fact]
    public void Constructor_BodyWithSpacesAround_TrimsBody()
    {
        var message = new Message(Guid.NewGuid(), Guid.NewGuid(), "  Привет  ", DateTime.UtcNow);

        Assert.Equal("Привет", message.Body);
    }

    [Fact]
    public void MarkAsRead_AlreadyRead_KeepsFirstReadAt()
    {
        var message = new Message(Guid.NewGuid(), Guid.NewGuid(), "Привет", DateTime.UtcNow);
        var firstReadAt = new DateTime(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc);

        message.MarkAsRead(firstReadAt);
        message.MarkAsRead(firstReadAt.AddHours(1));

        Assert.Equal(firstReadAt, message.ReadAt);
    }
}
