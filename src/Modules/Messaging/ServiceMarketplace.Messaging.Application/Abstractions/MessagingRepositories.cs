using ServiceMarketplace.Messaging.Domain;

namespace ServiceMarketplace.Messaging.Application.Abstractions;

public interface IConversationThreadRepository
{
    Task<ConversationThread?> GetByIdAsync(string threadId, CancellationToken cancellationToken);
    Task<ConversationThread?> GetByRelatedEntityAsync(string relatedEntityType, string relatedEntityId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ConversationThread>> ListForParticipantAsync(string participantId, CancellationToken cancellationToken);
    Task SaveAsync(ConversationThread thread, CancellationToken cancellationToken);
}

public interface IMessageRepository
{
    Task<IReadOnlyList<Message>> ListByThreadAsync(string threadId, int take, CancellationToken cancellationToken);
    Task<Message?> GetLatestByThreadAsync(string threadId, CancellationToken cancellationToken);
    Task<Message?> GetByIdempotencyKeyAsync(string threadId, string idempotencyKey, CancellationToken cancellationToken);
    Task SaveAsync(Message message, CancellationToken cancellationToken);
}

public interface IConversationReadStateRepository
{
    Task<ConversationReadState?> GetAsync(string threadId, string participantUserId, CancellationToken cancellationToken);
    Task<IReadOnlyDictionary<string, ConversationReadState>> ListForParticipantAsync(string participantUserId, IEnumerable<string> threadIds, CancellationToken cancellationToken);
    Task<int> CountUnreadAsync(string participantUserId, CancellationToken cancellationToken);
    Task SaveAsync(ConversationReadState readState, CancellationToken cancellationToken);
}
