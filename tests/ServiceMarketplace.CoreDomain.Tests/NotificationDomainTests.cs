using ServiceMarketplace.Notifications.Domain;

namespace ServiceMarketplace.CoreDomain.Tests;

[TestClass]
public sealed class NotificationDomainTests
{
    [TestMethod]
    public void InAppNotification_IsSentButUnread_WhenCreated()
    {
        var notification = Notification.Create(
            "stage08-notification-1",
            "customer.demo@servicemarketplace.local",
            NotificationChannel.InApp,
            NotificationType.MessageReceived,
            NotificationPriority.High,
            "stage08-message-received",
            "New message from Demo Professional Services",
            "I’ll arrive between 9:00 and 9:30 AM.",
            "ConversationId",
            "conversation-1",
            Utc(2026, 5, 1, 12)).Value!;

        Assert.AreEqual(NotificationStatus.Sent, notification.Status);
        Assert.IsFalse(notification.IsRead);
        Assert.AreEqual(NotificationType.MessageReceived, notification.Type);
    }

    [TestMethod]
    public void Notification_MarkRead_IsIdempotent()
    {
        var notification = Notification.Create(
            "stage08-notification-1",
            "customer.demo@servicemarketplace.local",
            NotificationChannel.InApp,
            "stage08-message-received",
            "New message",
            "Your provider replied.",
            Utc(2026, 5, 1, 12)).Value!;

        notification.MarkRead(Utc(2026, 5, 1, 13));
        notification.MarkRead(Utc(2026, 5, 1, 14));

        Assert.IsTrue(notification.IsRead);
        Assert.AreEqual(Utc(2026, 5, 1, 13), notification.ReadUtc);
    }

    private static DateTime Utc(int year, int month, int day, int hour)
        => DateTime.SpecifyKind(new DateTime(year, month, day, hour, 0, 0), DateTimeKind.Utc);
}
