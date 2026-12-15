using AstrologyMatches.Notifications.Domain;
using AstrologyMatches.Shared.Exceptions;

namespace AstrologyMatches.Notifications.Tests;

public class NotificationTests
{
    [Fact]
    public void MarkAsRead_Twice_KeepsFirstReadAt()
    {
        Notification notification = CreateNotification("Новый мэтч");
        var firstReadAt = new DateTime(2026, 12, 15, 10, 0, 0, DateTimeKind.Utc);

        notification.MarkAsRead(firstReadAt);
        notification.MarkAsRead(firstReadAt.AddHours(1));

        Assert.True(notification.IsRead);
        Assert.Equal(firstReadAt, notification.ReadAt);
    }

    [Fact]
    public void Constructor_TooLongTitle_ThrowsValidationException()
    {
        string tooLongTitle = new('a', Notification.TitleMaxLength + 1);

        Assert.Throws<ValidationException>(() => CreateNotification(tooLongTitle));
    }

    private static Notification CreateNotification(string title)
    {
        return new Notification(
            Guid.NewGuid(),
            NotificationType.NewMatch,
            title,
            "У вас взаимная симпатия",
            actorId: null,
            matchId: null,
            payload: null,
            DateTime.UtcNow);
    }
}
