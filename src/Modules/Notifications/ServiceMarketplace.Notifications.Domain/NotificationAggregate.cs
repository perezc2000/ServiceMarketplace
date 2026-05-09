using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.Notifications.Domain;

public sealed class Notification
{
    private Notification(
        string id,
        string recipientUserId,
        NotificationChannel channel,
        NotificationType type,
        NotificationPriority priority,
        string templateKey,
        string subject,
        string body,
        string? contextType,
        string? contextId,
        NotificationStatus status,
        DateTime createdUtc,
        DateTime? scheduledUtc,
        DateTime? sentUtc,
        DateTime? readUtc,
        string? failureReason)
    {
        Id = id;
        RecipientUserId = recipientUserId;
        Channel = channel;
        Type = type;
        Priority = priority;
        TemplateKey = templateKey;
        Subject = subject;
        Body = body;
        ContextType = contextType;
        ContextId = contextId;
        Status = status;
        CreatedUtc = createdUtc;
        ScheduledUtc = scheduledUtc;
        SentUtc = sentUtc;
        ReadUtc = readUtc;
        FailureReason = failureReason;
    }

    public string Id { get; }
    public string RecipientUserId { get; }
    public NotificationChannel Channel { get; }
    public NotificationType Type { get; }
    public NotificationPriority Priority { get; }
    public string TemplateKey { get; }
    public string Subject { get; }
    public string Body { get; }
    public string? ContextType { get; }
    public string? ContextId { get; }
    public NotificationStatus Status { get; private set; }
    public DateTime CreatedUtc { get; }
    public DateTime? ScheduledUtc { get; private set; }
    public DateTime? SentUtc { get; private set; }
    public DateTime? ReadUtc { get; private set; }
    public string? FailureReason { get; private set; }
    public bool IsRead => ReadUtc.HasValue;

    public static Result<Notification> Create(string id, string recipientUserId, NotificationChannel channel, string templateKey, string subject, string body, DateTime createdUtc)
        => Create(id, recipientUserId, channel, NotificationType.SystemNotice, NotificationPriority.Normal, templateKey, subject, body, null, null, createdUtc);

    public static Result<Notification> Create(
        string id,
        string recipientUserId,
        NotificationChannel channel,
        NotificationType type,
        NotificationPriority priority,
        string templateKey,
        string subject,
        string body,
        string? contextType,
        string? contextId,
        DateTime createdUtc)
    {
        if (new[] { id, recipientUserId, templateKey, subject, body }.Any(string.IsNullOrWhiteSpace))
        {
            return Result<Notification>.Failure(new Error("notifications.notification.required", "Notification metadata is incomplete."));
        }

        if (createdUtc.Kind != DateTimeKind.Utc)
        {
            return Result<Notification>.Failure(new Error("notifications.notification.created_utc_required", "Notification timestamps must use UTC."));
        }

        return Result<Notification>.Success(new Notification(
            id.Trim(),
            recipientUserId.Trim(),
            channel,
            type,
            priority,
            templateKey.Trim(),
            subject.Trim(),
            body.Trim(),
            CleanOptional(contextType),
            CleanOptional(contextId),
            channel == NotificationChannel.InApp ? NotificationStatus.Sent : NotificationStatus.Pending,
            createdUtc,
            null,
            channel == NotificationChannel.InApp ? createdUtc : null,
            null,
            null));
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

    public Result MarkRead(DateTime readUtc)
    {
        if (readUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("notifications.notification.read_utc_required", "Notification read timestamps must use UTC."));
        }

        ReadUtc ??= readUtc;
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

    public static Notification Rehydrate(
        string id,
        string recipientUserId,
        NotificationChannel channel,
        NotificationType type,
        NotificationPriority priority,
        string templateKey,
        string subject,
        string body,
        string? contextType,
        string? contextId,
        NotificationStatus status,
        DateTime createdUtc,
        DateTime? scheduledUtc,
        DateTime? sentUtc,
        DateTime? readUtc,
        string? failureReason)
        => new(
            id,
            recipientUserId,
            channel,
            type,
            priority,
            templateKey,
            subject,
            body,
            CleanOptional(contextType),
            CleanOptional(contextId),
            status,
            EnsureUtc(createdUtc),
            scheduledUtc.HasValue ? EnsureUtc(scheduledUtc.Value) : null,
            sentUtc.HasValue ? EnsureUtc(sentUtc.Value) : null,
            readUtc.HasValue ? EnsureUtc(readUtc.Value) : null,
            CleanOptional(failureReason));

    private static string? CleanOptional(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static DateTime EnsureUtc(DateTime value)
        => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}

public enum NotificationChannel
{
    InApp = 1,
    Email = 2,
    Sms = 3,
    Push = 4
}

public enum NotificationType
{
    MessageReceived = 1,
    QuoteReceived = 2,
    QuoteUpdated = 3,
    BookingConfirmed = 4,
    BookingReminder = 5,
    RescheduleRequested = 6,
    ServiceCompleted = 7,
    ReviewEligible = 8,
    ProviderApproved = 9,
    SupportUpdate = 10,
    SystemNotice = 11,
    PaymentStatusChanged = 50,
    PayoutStatusChanged = 51,
    SubscriptionRenewalReminder = 52,
    DisputeUpdate = 53
}

public enum NotificationPriority
{
    Low = 1,
    Normal = 2,
    High = 3
}

public enum NotificationStatus
{
    Pending = 1,
    Scheduled = 2,
    Sent = 3,
    Failed = 4
}
