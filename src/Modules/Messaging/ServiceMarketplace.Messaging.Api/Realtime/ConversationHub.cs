using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using ServiceMarketplace.Messaging.Application.Abstractions;
using ServiceMarketplace.ServiceDefaults.Authentication;
using ServiceMarketplace.SharedKernel.Security;

namespace ServiceMarketplace.Messaging.Api.Realtime;

[Authorize(Policy = AuthorizationPolicies.AuthenticatedUser)]
public sealed class ConversationHub(
    IConversationThreadRepository threadRepository,
    ICurrentUserAccessor currentUserAccessor)
    : Hub
{
    public async Task JoinConversation(string threadId)
    {
        var currentUser = currentUserAccessor.GetCurrentUser();
        if (!currentUser.IsAuthenticated || string.IsNullOrWhiteSpace(currentUser.UserId))
        {
            throw new HubException("Authentication is required.");
        }

        var thread = await threadRepository.GetByIdAsync(threadId, Context.ConnectionAborted);
        if (thread is null || !thread.HasParticipant(currentUser.UserId))
        {
            throw new HubException("Conversation access denied.");
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, ConversationRealtimeGroups.Thread(thread.Id), Context.ConnectionAborted);
    }
}

public static class ConversationRealtimeGroups
{
    public static string Thread(string threadId) => $"conversation:{threadId}";
}
