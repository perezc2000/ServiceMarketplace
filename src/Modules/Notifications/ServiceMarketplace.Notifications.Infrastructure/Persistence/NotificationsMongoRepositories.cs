using Microsoft.Extensions.Options;
using MongoDB.Driver;
using ServiceMarketplace.Notifications.Application.Abstractions;
using ServiceMarketplace.Notifications.Domain;
using ServiceMarketplace.SharedKernel.Configuration;

namespace ServiceMarketplace.Notifications.Infrastructure.Persistence;

public sealed class MongoNotificationRepository(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : INotificationRepository
{
    private IMongoCollection<NotificationDocument> Collection => database.GetCollection<NotificationDocument>(NotificationsMongoSchema.Notifications(mongoOptions.Value.CollectionPrefix));
    public async Task<Notification?> GetByIdAsync(string notificationId, CancellationToken cancellationToken) => MapOrDefault(await Collection.Find(document => document.Id == notificationId).FirstOrDefaultAsync(cancellationToken));
    public async Task<IReadOnlyList<Notification>> ListPendingAsync(DateTime dueBeforeUtc, int take, CancellationToken cancellationToken) => (await Collection.Find(document => (document.Status == NotificationStatus.Pending || document.Status == NotificationStatus.Scheduled) && (document.ScheduledUtc == null || document.ScheduledUtc <= EnsureUtc(dueBeforeUtc))).SortBy(document => document.CreatedUtc).Limit(Math.Max(1, take)).ToListAsync(cancellationToken)).Select(Map).ToList();
    public Task SaveAsync(Notification notification, CancellationToken cancellationToken) => Collection.ReplaceOneAsync(document => document.Id == notification.Id, Map(notification), new ReplaceOptions { IsUpsert = true }, cancellationToken);
    private static Notification? MapOrDefault(NotificationDocument? document) => document is null ? null : Map(document);
    private static Notification Map(NotificationDocument document) { var result = Notification.Create(document.Id, document.RecipientUserId, document.Channel, document.TemplateKey, document.Subject, document.Body, EnsureUtc(document.CreatedUtc)); var notification = result.Value!; if (document.Status == NotificationStatus.Scheduled && document.ScheduledUtc.HasValue) notification.Schedule(EnsureUtc(document.ScheduledUtc.Value)); if (document.Status == NotificationStatus.Sent && document.SentUtc.HasValue) notification.MarkSent(EnsureUtc(document.SentUtc.Value)); if (document.Status == NotificationStatus.Failed) notification.MarkFailed(document.FailureReason ?? "unknown", EnsureUtc(document.SentUtc ?? document.CreatedUtc)); return notification; }
    private static NotificationDocument Map(Notification notification) => new() { Id = notification.Id, RecipientUserId = notification.RecipientUserId, Channel = notification.Channel, TemplateKey = notification.TemplateKey, Subject = notification.Subject, Body = notification.Body, Status = notification.Status, CreatedUtc = EnsureUtc(notification.CreatedUtc), ScheduledUtc = notification.ScheduledUtc, SentUtc = notification.SentUtc, FailureReason = notification.FailureReason };
    private static DateTime EnsureUtc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}
