namespace ServiceMarketplace.Contracts.Notifications;

public sealed record CreateInAppNotificationRequest(
    string RecipientUserId,
    string Type,
    string Subject,
    string Body,
    string Priority = "Normal",
    string? ContextType = null,
    string? ContextId = null,
    string? IdempotencyKey = null);

public sealed record NotificationResponse(
    string Id,
    string RecipientUserId,
    string Channel,
    string Type,
    string TemplateKey,
    string Subject,
    string Body,
    string Priority,
    string Status,
    string? ContextType,
    string? ContextId,
    bool IsRead,
    DateTime CreatedUtc,
    DateTime? ReadUtc,
    DateTime? ScheduledUtc,
    DateTime? SentUtc);

public sealed record NotificationUnreadCountResponse(
    string UserId,
    int Count);
