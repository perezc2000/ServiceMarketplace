using Microsoft.Extensions.Options;
using MongoDB.Driver;
using ServiceMarketplace.Messaging.Application.Abstractions;
using ServiceMarketplace.Messaging.Domain;
using ServiceMarketplace.SharedKernel.Configuration;

namespace ServiceMarketplace.Messaging.Infrastructure.Persistence;

public sealed class MongoConversationThreadRepository(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : IConversationThreadRepository
{
    private IMongoCollection<ConversationThreadDocument> Collection => database.GetCollection<ConversationThreadDocument>(MessagingMongoSchema.ConversationThreads(mongoOptions.Value.CollectionPrefix));

    public async Task<ConversationThread?> GetByIdAsync(string threadId, CancellationToken cancellationToken)
        => MapOrDefault(await Collection.Find(document => document.Id == threadId).FirstOrDefaultAsync(cancellationToken));

    public async Task<ConversationThread?> GetByRelatedEntityAsync(string relatedEntityType, string relatedEntityId, CancellationToken cancellationToken)
        => MapOrDefault(await Collection.Find(document => document.RelatedEntityType == relatedEntityType && document.RelatedEntityId == relatedEntityId).FirstOrDefaultAsync(cancellationToken));

    public async Task<IReadOnlyList<ConversationThread>> ListForParticipantAsync(string participantId, CancellationToken cancellationToken)
        => (await Collection.Find(Builders<ConversationThreadDocument>.Filter.AnyEq(document => document.ParticipantIds, participantId))
            .SortByDescending(document => document.UpdatedUtc)
            .ToListAsync(cancellationToken)).Select(Map).ToList();

    public Task SaveAsync(ConversationThread thread, CancellationToken cancellationToken)
        => Collection.ReplaceOneAsync(document => document.Id == thread.Id, Map(thread), new ReplaceOptions { IsUpsert = true }, cancellationToken);

    private static ConversationThread? MapOrDefault(ConversationThreadDocument? document) => document is null ? null : Map(document);

    private static ConversationThread Map(ConversationThreadDocument document)
    {
        var participants = document.Participants.Count > 0
            ? document.Participants.Select(MapParticipant).ToArray()
            : document.ParticipantIds.Select(id => new ConversationParticipant(id, id, ParticipantRole.Member)).ToArray();

        return ConversationThread.Rehydrate(
            document.Id,
            document.RelatedEntityType,
            document.RelatedEntityId,
            participants,
            document.Status,
            EnsureUtc(document.CreatedUtc),
            EnsureUtc(document.UpdatedUtc),
            document.LastMessagePreview,
            document.Subject,
            document.ContextSummary);
    }

    private static ConversationThreadDocument Map(ConversationThread thread)
        => new()
        {
            Id = thread.Id,
            RelatedEntityType = thread.RelatedEntityType,
            RelatedEntityId = thread.RelatedEntityId,
            ParticipantIds = thread.ParticipantIds.ToList(),
            Participants = thread.Participants.Select(MapParticipant).ToList(),
            Status = thread.Status,
            LastMessagePreview = thread.LastMessagePreview,
            Subject = thread.Subject,
            ContextSummary = thread.ContextSummary,
            CreatedUtc = EnsureUtc(thread.CreatedUtc),
            UpdatedUtc = EnsureUtc(thread.UpdatedUtc)
        };

    private static ConversationParticipant MapParticipant(ConversationParticipantDocument document)
        => new(document.UserId, document.DisplayName, document.Role);

    private static ConversationParticipantDocument MapParticipant(ConversationParticipant participant)
        => new() { UserId = participant.UserId, DisplayName = participant.DisplayName, Role = participant.Role };

    private static DateTime EnsureUtc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}

public sealed class MongoMessageRepository(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : IMessageRepository
{
    private IMongoCollection<MessageDocument> Collection => database.GetCollection<MessageDocument>(MessagingMongoSchema.Messages(mongoOptions.Value.CollectionPrefix));

    public async Task<IReadOnlyList<Message>> ListByThreadAsync(string threadId, int take, CancellationToken cancellationToken)
        => (await Collection.Find(document => document.ThreadId == threadId)
            .SortByDescending(document => document.CreatedUtc)
            .Limit(Math.Max(1, take))
            .ToListAsync(cancellationToken)).Select(Map).ToList();

    public async Task<Message?> GetLatestByThreadAsync(string threadId, CancellationToken cancellationToken)
        => MapOrDefault(await Collection.Find(document => document.ThreadId == threadId).SortByDescending(document => document.CreatedUtc).FirstOrDefaultAsync(cancellationToken));

    public async Task<Message?> GetByIdempotencyKeyAsync(string threadId, string idempotencyKey, CancellationToken cancellationToken)
        => MapOrDefault(await Collection.Find(document => document.ThreadId == threadId && document.IdempotencyKey == idempotencyKey).FirstOrDefaultAsync(cancellationToken));

    public Task SaveAsync(Message message, CancellationToken cancellationToken)
        => Collection.ReplaceOneAsync(document => document.Id == message.Id, Map(message), new ReplaceOptions { IsUpsert = true }, cancellationToken);

    private static Message? MapOrDefault(MessageDocument? document) => document is null ? null : Map(document);

    private static Message Map(MessageDocument document)
        => Message.Rehydrate(
            document.Id,
            document.ThreadId,
            document.SenderUserId,
            document.Body,
            document.IdempotencyKey,
            document.Kind == default ? MessageKind.User : document.Kind,
            document.SystemCode,
            document.State,
            EnsureUtc(document.CreatedUtc),
            document.DeliveredUtc);

    private static MessageDocument Map(Message message)
        => new()
        {
            Id = message.Id,
            ThreadId = message.ThreadId,
            SenderUserId = message.SenderUserId,
            Body = message.Body,
            IdempotencyKey = message.IdempotencyKey,
            Kind = message.Kind,
            SystemCode = message.SystemCode,
            State = message.State,
            CreatedUtc = EnsureUtc(message.CreatedUtc),
            DeliveredUtc = message.DeliveredUtc
        };

    private static DateTime EnsureUtc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}

public sealed class MongoConversationReadStateRepository(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : IConversationReadStateRepository
{
    private IMongoCollection<ConversationReadStateDocument> Collection => database.GetCollection<ConversationReadStateDocument>(MessagingMongoSchema.ConversationReadStates(mongoOptions.Value.CollectionPrefix));

    public async Task<ConversationReadState?> GetAsync(string threadId, string participantUserId, CancellationToken cancellationToken)
        => MapOrDefault(await Collection.Find(document => document.ThreadId == threadId && document.ParticipantUserId == participantUserId).FirstOrDefaultAsync(cancellationToken));

    public async Task<IReadOnlyDictionary<string, ConversationReadState>> ListForParticipantAsync(string participantUserId, IEnumerable<string> threadIds, CancellationToken cancellationToken)
    {
        var threadIdList = threadIds.Where(value => !string.IsNullOrWhiteSpace(value)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (threadIdList.Length == 0)
        {
            return new Dictionary<string, ConversationReadState>(StringComparer.OrdinalIgnoreCase);
        }

        var filter = Builders<ConversationReadStateDocument>.Filter.Eq(document => document.ParticipantUserId, participantUserId)
            & Builders<ConversationReadStateDocument>.Filter.In(document => document.ThreadId, threadIdList);

        return (await Collection.Find(filter).ToListAsync(cancellationToken))
            .Select(Map)
            .ToDictionary(readState => readState.ThreadId, StringComparer.OrdinalIgnoreCase);
    }

    public async Task<int> CountUnreadAsync(string participantUserId, CancellationToken cancellationToken)
    {
        var states = await Collection.Find(document => document.ParticipantUserId == participantUserId && document.UnreadCount > 0).ToListAsync(cancellationToken);
        return states.Sum(document => Math.Max(0, document.UnreadCount));
    }

    public Task SaveAsync(ConversationReadState readState, CancellationToken cancellationToken)
        => Collection.ReplaceOneAsync(
            document => document.ThreadId == readState.ThreadId && document.ParticipantUserId == readState.ParticipantUserId,
            Map(readState),
            new ReplaceOptions { IsUpsert = true },
            cancellationToken);

    private static ConversationReadState? MapOrDefault(ConversationReadStateDocument? document) => document is null ? null : Map(document);

    private static ConversationReadState Map(ConversationReadStateDocument document)
        => ConversationReadState.Rehydrate(document.ThreadId, document.ParticipantUserId, document.LastReadMessageCreatedUtc, document.UnreadCount, document.UpdatedUtc);

    private static ConversationReadStateDocument Map(ConversationReadState readState)
        => new()
        {
            Id = $"{readState.ThreadId}:{readState.ParticipantUserId}",
            ThreadId = readState.ThreadId,
            ParticipantUserId = readState.ParticipantUserId,
            LastReadMessageCreatedUtc = readState.LastReadMessageCreatedUtc,
            UnreadCount = readState.UnreadCount,
            UpdatedUtc = readState.UpdatedUtc
        };
}
