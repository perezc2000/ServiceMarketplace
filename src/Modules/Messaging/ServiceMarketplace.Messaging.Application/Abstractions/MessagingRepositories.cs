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
    Task<Message?> GetByIdempotencyKeyAsync(string threadId, string idempotencyKey, CancellationToken cancellationToken);
    Task SaveAsync(Message message, CancellationToken cancellationToken);
}
