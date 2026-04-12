using Microsoft.Extensions.Options;
using MongoDB.Driver;
using ServiceMarketplace.Messaging.Application.Abstractions;
using ServiceMarketplace.Messaging.Domain;
using ServiceMarketplace.SharedKernel.Configuration;

namespace ServiceMarketplace.Messaging.Infrastructure.Persistence;

public sealed class MongoConversationThreadRepository(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : IConversationThreadRepository
{
    private IMongoCollection<ConversationThreadDocument> Collection => database.GetCollection<ConversationThreadDocument>(MessagingMongoSchema.ConversationThreads(mongoOptions.Value.CollectionPrefix));
    public async Task<ConversationThread?> GetByIdAsync(string threadId, CancellationToken cancellationToken) => MapOrDefault(await Collection.Find(document => document.Id == threadId).FirstOrDefaultAsync(cancellationToken));
    public async Task<ConversationThread?> GetByRelatedEntityAsync(string relatedEntityType, string relatedEntityId, CancellationToken cancellationToken) => MapOrDefault(await Collection.Find(document => document.RelatedEntityType == relatedEntityType && document.RelatedEntityId == relatedEntityId).FirstOrDefaultAsync(cancellationToken));
    public async Task<IReadOnlyList<ConversationThread>> ListForParticipantAsync(string participantId, CancellationToken cancellationToken) => (await Collection.Find(Builders<ConversationThreadDocument>.Filter.AnyEq(document => document.ParticipantIds, participantId)).SortByDescending(document => document.UpdatedUtc).ToListAsync(cancellationToken)).Select(Map).ToList();
    public Task SaveAsync(ConversationThread thread, CancellationToken cancellationToken) => Collection.ReplaceOneAsync(document => document.Id == thread.Id, Map(thread), new ReplaceOptions { IsUpsert = true }, cancellationToken);
    private static ConversationThread? MapOrDefault(ConversationThreadDocument? document) => document is null ? null : Map(document);
    private static ConversationThread Map(ConversationThreadDocument document) { var result = ConversationThread.Create(document.Id, document.RelatedEntityType, document.RelatedEntityId, document.ParticipantIds, EnsureUtc(document.CreatedUtc)); var thread = result.Value!; if (!string.IsNullOrWhiteSpace(document.LastMessagePreview)) thread.RecordMessage(document.LastMessagePreview, EnsureUtc(document.UpdatedUtc)); if (document.Status == ThreadStatus.Archived) thread.Archive(EnsureUtc(document.UpdatedUtc)); return thread; }
    private static ConversationThreadDocument Map(ConversationThread thread) => new() { Id = thread.Id, RelatedEntityType = thread.RelatedEntityType, RelatedEntityId = thread.RelatedEntityId, ParticipantIds = thread.ParticipantIds.ToList(), Status = thread.Status, LastMessagePreview = thread.LastMessagePreview, CreatedUtc = EnsureUtc(thread.CreatedUtc), UpdatedUtc = EnsureUtc(thread.UpdatedUtc) };
    private static DateTime EnsureUtc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}

public sealed class MongoMessageRepository(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : IMessageRepository
{
    private IMongoCollection<MessageDocument> Collection => database.GetCollection<MessageDocument>(MessagingMongoSchema.Messages(mongoOptions.Value.CollectionPrefix));
    public async Task<IReadOnlyList<Message>> ListByThreadAsync(string threadId, int take, CancellationToken cancellationToken) => (await Collection.Find(document => document.ThreadId == threadId).SortByDescending(document => document.CreatedUtc).Limit(Math.Max(1, take)).ToListAsync(cancellationToken)).Select(Map).ToList();
    public async Task<Message?> GetByIdempotencyKeyAsync(string threadId, string idempotencyKey, CancellationToken cancellationToken) => MapOrDefault(await Collection.Find(document => document.ThreadId == threadId && document.IdempotencyKey == idempotencyKey).FirstOrDefaultAsync(cancellationToken));
    public Task SaveAsync(Message message, CancellationToken cancellationToken) => Collection.ReplaceOneAsync(document => document.Id == message.Id, Map(message), new ReplaceOptions { IsUpsert = true }, cancellationToken);
    private static Message? MapOrDefault(MessageDocument? document) => document is null ? null : Map(document);
    private static Message Map(MessageDocument document) { var result = Message.Create(document.Id, document.ThreadId, document.SenderUserId, document.Body, document.IdempotencyKey, EnsureUtc(document.CreatedUtc)); var message = result.Value!; if (document.State == MessageState.Delivered && document.DeliveredUtc.HasValue) message.MarkDelivered(EnsureUtc(document.DeliveredUtc.Value)); if (document.State == MessageState.Failed) message.MarkFailed(EnsureUtc(document.DeliveredUtc ?? document.CreatedUtc)); return message; }
    private static MessageDocument Map(Message message) => new() { Id = message.Id, ThreadId = message.ThreadId, SenderUserId = message.SenderUserId, Body = message.Body, IdempotencyKey = message.IdempotencyKey, State = message.State, CreatedUtc = EnsureUtc(message.CreatedUtc), DeliveredUtc = message.DeliveredUtc };
    private static DateTime EnsureUtc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}
