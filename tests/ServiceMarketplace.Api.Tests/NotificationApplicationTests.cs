using ServiceMarketplace.Contracts.Notifications;
using ServiceMarketplace.Notifications.Application.Abstractions;
using ServiceMarketplace.Notifications.Application.UseCases;
using ServiceMarketplace.Notifications.Domain;

namespace ServiceMarketplace.Api.Tests;

[TestClass]
public sealed class NotificationApplicationTests
{
    [TestMethod]
    public async Task CreateInAppNotificationHandler_ReplaysByIdempotencyKey()
    {
        var repository = new InMemoryNotificationRepository();
        var dispatcher = new RecordingNotificationDispatcher();
        var handler = new CreateInAppNotificationHandler(repository, dispatcher, new FrozenTimeProvider(Utc(2026, 5, 1, 12)));
        var request = new CreateInAppNotificationRequest(
            "customer.demo@servicemarketplace.local",
            "MessageReceived",
            "New message from Demo Professional Services",
            "I’ll arrive between 9:00 and 9:30 AM.",
            "High",
            "ConversationId",
            "conversation-1",
            "stage08-notification-message-1");

        var first = await handler.HandleAsync(new CreateInAppNotificationCommand(request), CancellationToken.None);
        var second = await handler.HandleAsync(new CreateInAppNotificationCommand(request), CancellationToken.None);

        Assert.IsTrue(first.IsSuccess);
        Assert.IsTrue(second.IsSuccess);
        Assert.AreEqual(first.Value!.Id, second.Value!.Id);
        Assert.AreEqual(1, repository.Count);
        Assert.AreEqual(1, dispatcher.DispatchCount);
    }

    [TestMethod]
    public async Task MarkNotificationReadHandler_RejectsDifferentRecipient()
    {
        var repository = new InMemoryNotificationRepository();
        var notification = Notification.Create(
            "notification-1",
            "customer.demo@servicemarketplace.local",
            NotificationChannel.InApp,
            "stage08-message",
            "New message",
            "Your provider replied.",
            Utc(2026, 5, 1, 12)).Value!;
        await repository.SaveAsync(notification, CancellationToken.None);

        var handler = new MarkNotificationReadHandler(repository, new FrozenTimeProvider(Utc(2026, 5, 1, 13)));
        var result = await handler.HandleAsync(new MarkNotificationReadCommand("professional.demo@servicemarketplace.local", "notification-1"), CancellationToken.None);

        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual("notifications.notification.forbidden", result.Error.Code);
    }

    private static DateTime Utc(int year, int month, int day, int hour)
        => DateTime.SpecifyKind(new DateTime(year, month, day, hour, 0, 0), DateTimeKind.Utc);

    private sealed class FrozenTimeProvider(DateTime utcNow) : TimeProvider
    {
        private readonly DateTimeOffset now = new(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc));
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class RecordingNotificationDispatcher : INotificationDispatcher
    {
        public int DispatchCount { get; private set; }

        public Task DispatchAsync(Notification notification, CancellationToken cancellationToken)
        {
            DispatchCount++;
            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryNotificationRepository : INotificationRepository
    {
        private readonly Dictionary<string, Notification> notifications = new(StringComparer.OrdinalIgnoreCase);
        public int Count => notifications.Count;

        public Task<Notification?> GetByIdAsync(string notificationId, CancellationToken cancellationToken)
            => Task.FromResult(notifications.GetValueOrDefault(notificationId));

        public Task<Notification?> GetByIdempotencyKeyAsync(string recipientUserId, string idempotencyKey, CancellationToken cancellationToken)
            => Task.FromResult(notifications.Values.FirstOrDefault(notification =>
                string.Equals(notification.RecipientUserId, recipientUserId, StringComparison.OrdinalIgnoreCase)
                && string.Equals(notification.Id, idempotencyKey, StringComparison.OrdinalIgnoreCase)));

        public Task<IReadOnlyList<Notification>> ListForRecipientAsync(string recipientUserId, int take, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<Notification>>(notifications.Values.Where(notification => string.Equals(notification.RecipientUserId, recipientUserId, StringComparison.OrdinalIgnoreCase)).Take(take).ToArray());

        public Task<IReadOnlyList<Notification>> ListPendingAsync(DateTime dueBeforeUtc, int take, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<Notification>>(notifications.Values.Where(notification => notification.Status is NotificationStatus.Pending or NotificationStatus.Scheduled).Take(take).ToArray());

        public Task<int> CountUnreadAsync(string recipientUserId, CancellationToken cancellationToken)
            => Task.FromResult(notifications.Values.Count(notification => string.Equals(notification.RecipientUserId, recipientUserId, StringComparison.OrdinalIgnoreCase) && !notification.IsRead));

        public Task MarkAllReadAsync(string recipientUserId, DateTime readUtc, CancellationToken cancellationToken)
        {
            foreach (var notification in notifications.Values.Where(notification => string.Equals(notification.RecipientUserId, recipientUserId, StringComparison.OrdinalIgnoreCase)))
            {
                notification.MarkRead(readUtc);
            }

            return Task.CompletedTask;
        }

        public Task SaveAsync(Notification notification, CancellationToken cancellationToken)
        {
            notifications[notification.Id] = notification;
            return Task.CompletedTask;
        }
    }
}
