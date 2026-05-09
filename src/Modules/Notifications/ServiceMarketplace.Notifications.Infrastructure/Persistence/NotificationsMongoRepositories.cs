using Microsoft.Extensions.Options;
using MongoDB.Driver;
using ServiceMarketplace.Notifications.Application.Abstractions;
using ServiceMarketplace.Notifications.Domain;
using ServiceMarketplace.SharedKernel.Configuration;

namespace ServiceMarketplace.Notifications.Infrastructure.Persistence;

public sealed class MongoNotificationRepository(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : INotificationRepository
{
    private IMongoCollection<NotificationDocument> Collection => database.GetCollection<NotificationDocument>(NotificationsMongoSchema.Notifications(mongoOptions.Value.CollectionPrefix));

    public async Task<Notification?> GetByIdAsync(string notificationId, CancellationToken cancellationToken)
        => MapOrDefault(await Collection.Find(document => document.Id == notificationId).FirstOrDefaultAsync(cancellationToken));

    public async Task<Notification?> GetByIdempotencyKeyAsync(string recipientUserId, string idempotencyKey, CancellationToken cancellationToken)
        => MapOrDefault(await Collection.Find(document => document.RecipientUserId == recipientUserId && document.IdempotencyKey == idempotencyKey).FirstOrDefaultAsync(cancellationToken));

    public async Task<IReadOnlyList<Notification>> ListForRecipientAsync(string recipientUserId, int take, CancellationToken cancellationToken)
        => (await Collection.Find(document => document.RecipientUserId == recipientUserId)
            .SortByDescending(document => document.CreatedUtc)
            .Limit(Math.Max(1, take))
            .ToListAsync(cancellationToken)).Select(Map).ToList();

    public async Task<IReadOnlyList<Notification>> ListPendingAsync(DateTime dueBeforeUtc, int take, CancellationToken cancellationToken)
        => (await Collection.Find(document => (document.Status == NotificationStatus.Pending || document.Status == NotificationStatus.Scheduled) && (document.ScheduledUtc == null || document.ScheduledUtc <= EnsureUtc(dueBeforeUtc)))
            .SortBy(document => document.CreatedUtc)
            .Limit(Math.Max(1, take))
            .ToListAsync(cancellationToken)).Select(Map).ToList();

    public Task<int> CountUnreadAsync(string recipientUserId, CancellationToken cancellationToken)
        => Collection.CountDocumentsAsync(document => document.RecipientUserId == recipientUserId && document.Channel == NotificationChannel.InApp && document.ReadUtc == null, cancellationToken: cancellationToken)
            .ContinueWith(task => (int)Math.Min(int.MaxValue, task.Result), cancellationToken);

    public Task MarkAllReadAsync(string recipientUserId, DateTime readUtc, CancellationToken cancellationToken)
        => Collection.UpdateManyAsync(
            document => document.RecipientUserId == recipientUserId && document.Channel == NotificationChannel.InApp && document.ReadUtc == null,
            Builders<NotificationDocument>.Update.Set(document => document.ReadUtc, EnsureUtc(readUtc)),
            cancellationToken: cancellationToken);

    public Task SaveAsync(Notification notification, CancellationToken cancellationToken)
        => Collection.ReplaceOneAsync(document => document.Id == notification.Id, Map(notification), new ReplaceOptions { IsUpsert = true }, cancellationToken);

    private static Notification? MapOrDefault(NotificationDocument? document) => document is null ? null : Map(document);

    private static Notification Map(NotificationDocument document)
        => Notification.Rehydrate(
            document.Id,
            document.RecipientUserId,
            document.Channel,
            document.Type == default ? NotificationType.SystemNotice : document.Type,
            document.Priority == default ? NotificationPriority.Normal : document.Priority,
            document.TemplateKey,
            document.Subject,
            document.Body,
            document.ContextType,
            document.ContextId,
            document.Status,
            EnsureUtc(document.CreatedUtc),
            document.ScheduledUtc,
            document.SentUtc,
            document.ReadUtc,
            document.FailureReason);

    private static NotificationDocument Map(Notification notification)
        => new()
        {
            Id = notification.Id,
            RecipientUserId = notification.RecipientUserId,
            Channel = notification.Channel,
            Type = notification.Type,
            Priority = notification.Priority,
            IdempotencyKey = notification.Id,
            TemplateKey = notification.TemplateKey,
            Subject = notification.Subject,
            Body = notification.Body,
            ContextType = notification.ContextType,
            ContextId = notification.ContextId,
            Status = notification.Status,
            CreatedUtc = EnsureUtc(notification.CreatedUtc),
            ScheduledUtc = notification.ScheduledUtc,
            SentUtc = notification.SentUtc,
            ReadUtc = notification.ReadUtc,
            FailureReason = notification.FailureReason
        };

    private static DateTime EnsureUtc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}
