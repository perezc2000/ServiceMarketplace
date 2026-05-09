using Microsoft.AspNetCore.SignalR;
using ServiceMarketplace.Messaging.Application.Abstractions;

namespace ServiceMarketplace.Messaging.Api.Realtime;

public sealed class SignalRMessageRealtimeNotifier(IHubContext<ConversationHub> hubContext) : IMessageRealtimeNotifier
{
    public Task MessageSentAsync(ConversationMessageRealtimeEvent messageEvent, CancellationToken cancellationToken)
        => hubContext.Clients.Group(ConversationRealtimeGroups.Thread(messageEvent.ThreadId)).SendAsync(
            "conversation.messageSent",
            messageEvent.Message,
            cancellationToken);

    public Task ConversationReadAsync(ConversationReadRealtimeEvent readEvent, CancellationToken cancellationToken)
        => hubContext.Clients.Group(ConversationRealtimeGroups.Thread(readEvent.ThreadId)).SendAsync(
            "conversation.readStateChanged",
            readEvent,
            cancellationToken);
}
