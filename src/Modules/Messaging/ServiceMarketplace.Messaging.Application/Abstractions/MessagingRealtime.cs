using ServiceMarketplace.Contracts.Messaging;

namespace ServiceMarketplace.Messaging.Application.Abstractions;

public interface IMessageRealtimeNotifier
{
    Task MessageSentAsync(ConversationMessageRealtimeEvent messageEvent, CancellationToken cancellationToken);
    Task ConversationReadAsync(ConversationReadRealtimeEvent readEvent, CancellationToken cancellationToken);
}

public sealed record ConversationMessageRealtimeEvent(
    string ThreadId,
    string[] ParticipantUserIds,
    ConversationMessageResponse Message);

public sealed record ConversationReadRealtimeEvent(
    string ThreadId,
    string ParticipantUserId,
    int UnreadCount);

public sealed class NoopMessageRealtimeNotifier : IMessageRealtimeNotifier
{
    public Task MessageSentAsync(ConversationMessageRealtimeEvent messageEvent, CancellationToken cancellationToken) => Task.CompletedTask;
    public Task ConversationReadAsync(ConversationReadRealtimeEvent readEvent, CancellationToken cancellationToken) => Task.CompletedTask;
}
