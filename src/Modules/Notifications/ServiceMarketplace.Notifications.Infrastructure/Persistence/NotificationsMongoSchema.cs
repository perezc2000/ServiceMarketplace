using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using ServiceMarketplace.Notifications.Domain;
using ServiceMarketplace.SharedKernel.Diagnostics;

namespace ServiceMarketplace.Notifications.Infrastructure.Persistence;

public static class NotificationsMongoSchema
{
    public static string Notifications(string prefix) => $"{prefix}_notifications";
    public static string BootstrapState(string prefix) => $"{prefix}_bootstrap_state";

    public static IReadOnlyCollection<CreateIndexModel<NotificationDocument>> BuildNotificationIndexes() =>
    [
        new CreateIndexModel<NotificationDocument>(Builders<NotificationDocument>.IndexKeys.Ascending(document => document.RecipientUserId).Ascending(document => document.Status).Descending(document => document.CreatedUtc), new CreateIndexOptions { Name = "ix_notifications_recipient_status_created_utc" }),
        new CreateIndexModel<NotificationDocument>(Builders<NotificationDocument>.IndexKeys.Ascending(document => document.Status).Ascending(document => document.ScheduledUtc), new CreateIndexOptions { Name = "ix_notifications_status_scheduled_utc" })
    ];

    public static CreateIndexModel<ModuleBootstrapStateDocument> BuildBootstrapStateIndex(string prefix) => new(Builders<ModuleBootstrapStateDocument>.IndexKeys.Ascending(document => document.ModuleName), new CreateIndexOptions { Unique = true, Name = $"ux_{prefix}_bootstrap_state_module_name" });
}

public sealed class NotificationDocument { [BsonId] public string Id { get; set; } = string.Empty; public string RecipientUserId { get; set; } = string.Empty; public NotificationChannel Channel { get; set; } public string TemplateKey { get; set; } = string.Empty; public string Subject { get; set; } = string.Empty; public string Body { get; set; } = string.Empty; public NotificationStatus Status { get; set; } public DateTime CreatedUtc { get; set; } public DateTime? ScheduledUtc { get; set; } public DateTime? SentUtc { get; set; } public string? FailureReason { get; set; } }
