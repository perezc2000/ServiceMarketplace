using ServiceMarketplace.Notifications.Domain;

namespace ServiceMarketplace.Notifications.Application.Abstractions;

public interface INotificationRepository
{
    Task<Notification?> GetByIdAsync(string notificationId, CancellationToken cancellationToken);
    Task<IReadOnlyList<Notification>> ListPendingAsync(DateTime dueBeforeUtc, int take, CancellationToken cancellationToken);
    Task SaveAsync(Notification notification, CancellationToken cancellationToken);
}
