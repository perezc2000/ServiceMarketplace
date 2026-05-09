using ServiceMarketplace.Notifications.Domain;

namespace ServiceMarketplace.Notifications.Application.Abstractions;

public interface INotificationDispatcher
{
    Task DispatchAsync(Notification notification, CancellationToken cancellationToken);
}

public sealed class NoopNotificationDispatcher : INotificationDispatcher
{
    public Task DispatchAsync(Notification notification, CancellationToken cancellationToken) => Task.CompletedTask;
}
