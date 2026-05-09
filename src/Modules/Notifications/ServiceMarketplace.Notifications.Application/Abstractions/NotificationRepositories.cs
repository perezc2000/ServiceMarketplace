using ServiceMarketplace.Notifications.Domain;

namespace ServiceMarketplace.Notifications.Application.Abstractions;

public interface INotificationRepository
{
    Task<Notification?> GetByIdAsync(string notificationId, CancellationToken cancellationToken);
    Task<Notification?> GetByIdempotencyKeyAsync(string recipientUserId, string idempotencyKey, CancellationToken cancellationToken);
    Task<IReadOnlyList<Notification>> ListForRecipientAsync(string recipientUserId, int take, CancellationToken cancellationToken);
    Task<IReadOnlyList<Notification>> ListPendingAsync(DateTime dueBeforeUtc, int take, CancellationToken cancellationToken);
    Task<int> CountUnreadAsync(string recipientUserId, CancellationToken cancellationToken);
    Task MarkAllReadAsync(string recipientUserId, DateTime readUtc, CancellationToken cancellationToken);
    Task SaveAsync(Notification notification, CancellationToken cancellationToken);
}
