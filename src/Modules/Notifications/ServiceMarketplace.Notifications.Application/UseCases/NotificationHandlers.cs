using ServiceMarketplace.Contracts.Notifications;
using ServiceMarketplace.Notifications.Application.Abstractions;
using ServiceMarketplace.Notifications.Domain;
using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.Notifications.Application.UseCases;

public sealed record CreateInAppNotificationCommand(CreateInAppNotificationRequest Request);
public sealed record ListNotificationsQuery(string CurrentUserId, int Take);
public sealed record MarkNotificationReadCommand(string CurrentUserId, string NotificationId);
public sealed record MarkAllNotificationsReadCommand(string CurrentUserId);
public sealed record GetUnreadNotificationCountQuery(string CurrentUserId);

public sealed class CreateInAppNotificationHandler(
    INotificationRepository notificationRepository,
    INotificationDispatcher notificationDispatcher,
    TimeProvider timeProvider)
{
    public async Task<Result<NotificationResponse>> HandleAsync(CreateInAppNotificationCommand command, CancellationToken cancellationToken)
    {
        var request = command.Request;
        if (!string.IsNullOrWhiteSpace(request.IdempotencyKey))
        {
            var existing = await notificationRepository.GetByIdempotencyKeyAsync(request.RecipientUserId, request.IdempotencyKey, cancellationToken);
            if (existing is not null)
            {
                return Result<NotificationResponse>.Success(NotificationHandlerSupport.Map(existing));
            }
        }

        var type = NotificationHandlerSupport.ParseEnum(request.Type, NotificationType.SystemNotice);
        var priority = NotificationHandlerSupport.ParseEnum(request.Priority, NotificationPriority.Normal);
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var notificationResult = Notification.Create(
            request.IdempotencyKey ?? Guid.NewGuid().ToString("N"),
            request.RecipientUserId,
            NotificationChannel.InApp,
            type,
            priority,
            request.IdempotencyKey ?? type.ToString(),
            request.Subject,
            request.Body,
            request.ContextType,
            request.ContextId,
            utcNow);

        if (notificationResult.IsFailure)
        {
            return Result<NotificationResponse>.Failure(notificationResult.Error);
        }

        var notification = notificationResult.Value!;
        await notificationRepository.SaveAsync(notification, cancellationToken);
        await notificationDispatcher.DispatchAsync(notification, cancellationToken);
        return Result<NotificationResponse>.Success(NotificationHandlerSupport.Map(notification));
    }
}

public sealed class ListNotificationsHandler(INotificationRepository notificationRepository)
{
    public async Task<Result<IReadOnlyList<NotificationResponse>>> HandleAsync(ListNotificationsQuery query, CancellationToken cancellationToken)
    {
        var notifications = await notificationRepository.ListForRecipientAsync(query.CurrentUserId, Math.Clamp(query.Take, 1, 100), cancellationToken);
        return Result<IReadOnlyList<NotificationResponse>>.Success(notifications.Select(NotificationHandlerSupport.Map).ToArray());
    }
}

public sealed class MarkNotificationReadHandler(INotificationRepository notificationRepository, TimeProvider timeProvider)
{
    public async Task<Result<NotificationResponse>> HandleAsync(MarkNotificationReadCommand command, CancellationToken cancellationToken)
    {
        var notification = await notificationRepository.GetByIdAsync(command.NotificationId, cancellationToken);
        if (notification is null)
        {
            return Result<NotificationResponse>.Failure(new Error("notifications.notification.missing", "The requested notification could not be found."));
        }

        if (!string.Equals(notification.RecipientUserId, command.CurrentUserId, StringComparison.OrdinalIgnoreCase))
        {
            return Result<NotificationResponse>.Failure(new Error("notifications.notification.forbidden", "The current user cannot access the requested notification."));
        }

        var readResult = notification.MarkRead(timeProvider.GetUtcNow().UtcDateTime);
        if (readResult.IsFailure)
        {
            return Result<NotificationResponse>.Failure(readResult.Error);
        }

        await notificationRepository.SaveAsync(notification, cancellationToken);
        return Result<NotificationResponse>.Success(NotificationHandlerSupport.Map(notification));
    }
}

public sealed class MarkAllNotificationsReadHandler(INotificationRepository notificationRepository, TimeProvider timeProvider)
{
    public async Task<Result<NotificationUnreadCountResponse>> HandleAsync(MarkAllNotificationsReadCommand command, CancellationToken cancellationToken)
    {
        await notificationRepository.MarkAllReadAsync(command.CurrentUserId, timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        return Result<NotificationUnreadCountResponse>.Success(new NotificationUnreadCountResponse(command.CurrentUserId, 0));
    }
}

public sealed class GetUnreadNotificationCountHandler(INotificationRepository notificationRepository)
{
    public async Task<Result<NotificationUnreadCountResponse>> HandleAsync(GetUnreadNotificationCountQuery query, CancellationToken cancellationToken)
    {
        var unreadCount = await notificationRepository.CountUnreadAsync(query.CurrentUserId, cancellationToken);
        return Result<NotificationUnreadCountResponse>.Success(new NotificationUnreadCountResponse(query.CurrentUserId, unreadCount));
    }
}

internal static class NotificationHandlerSupport
{
    internal static TEnum ParseEnum<TEnum>(string value, TEnum fallback)
        where TEnum : struct
        => Enum.TryParse<TEnum>(value, true, out var parsed) ? parsed : fallback;

    internal static NotificationResponse Map(Notification notification)
        => new(
            notification.Id,
            notification.RecipientUserId,
            notification.Channel.ToString(),
            notification.Type.ToString(),
            notification.TemplateKey,
            notification.Subject,
            notification.Body,
            notification.Priority.ToString(),
            notification.Status.ToString(),
            notification.ContextType,
            notification.ContextId,
            notification.IsRead,
            notification.CreatedUtc,
            notification.ReadUtc,
            notification.ScheduledUtc,
            notification.SentUtc);
}
