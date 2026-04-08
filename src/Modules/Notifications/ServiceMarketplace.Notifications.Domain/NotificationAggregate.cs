using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.Notifications.Domain;

public sealed class Notification
{
    private Notification(string id, string recipientUserId, NotificationChannel channel, string templateKey, string subject, string body, NotificationStatus status, DateTime createdUtc, DateTime? scheduledUtc, DateTime? sentUtc, string? failureReason)
    {
        Id = id;
        RecipientUserId = recipientUserId;
        Channel = channel;
        TemplateKey = templateKey;
        Subject = subject;
        Body = body;
        Status = status;
        CreatedUtc = createdUtc;
        ScheduledUtc = scheduledUtc;
        SentUtc = sentUtc;
        FailureReason = failureReason;
    }

    public string Id { get; }
    public string RecipientUserId { get; }
    public NotificationChannel Channel { get; }
    public string TemplateKey { get; }
    public string Subject { get; }
    public string Body { get; }
    public NotificationStatus Status { get; private set; }
    public DateTime CreatedUtc { get; }
    public DateTime? ScheduledUtc { get; private set; }
    public DateTime? SentUtc { get; private set; }
    public string? FailureReason { get; private set; }

    public static Result<Notification> Create(string id, string recipientUserId, NotificationChannel channel, string templateKey, string subject, string body, DateTime createdUtc)
    {
        if (new[] { id, recipientUserId, templateKey, subject, body }.Any(string.IsNullOrWhiteSpace))
        {
            return Result<Notification>.Failure(new Error("notifications.notification.required", "Notification metadata is incomplete."));
        }

        if (createdUtc.Kind != DateTimeKind.Utc)
        {
            return Result<Notification>.Failure(new Error("notifications.notification.created_utc_required", "Notification timestamps must use UTC."));
        }

        return Result<Notification>.Success(new Notification(id.Trim(), recipientUserId.Trim(), channel, templateKey.Trim(), subject.Trim(), body.Trim(), NotificationStatus.Pending, createdUtc, null, null, null));
    }

    public Result Schedule(DateTime scheduledUtc)
    {
        if (scheduledUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("notifications.notification.scheduled_utc_required", "Notification scheduling must use UTC."));
        }

        Status = NotificationStatus.Scheduled;
        ScheduledUtc = scheduledUtc;
        return Result.Success();
    }

    public Result MarkSent(DateTime sentUtc)
    {
        if (sentUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("notifications.notification.sent_utc_required", "Notification delivery timestamps must use UTC."));
        }

        Status = NotificationStatus.Sent;
        SentUtc = sentUtc;
        FailureReason = null;
        return Result.Success();
    }

    public Result MarkFailed(string failureReason, DateTime failedUtc)
    {
        if (string.IsNullOrWhiteSpace(failureReason))
        {
            return Result.Failure(new Error("notifications.notification.failure_reason_required", "Notification failures must record a reason."));
        }

        if (failedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("notifications.notification.failed_utc_required", "Notification failure timestamps must use UTC."));
        }

        Status = NotificationStatus.Failed;
        FailureReason = failureReason.Trim();
        return Result.Success();
    }
}

public enum NotificationChannel
{
    InApp = 1,
    Email = 2,
    Sms = 3,
    Push = 4
}

public enum NotificationStatus
{
    Pending = 1,
    Scheduled = 2,
    Sent = 3,
    Failed = 4
}

