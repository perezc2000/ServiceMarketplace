namespace ServiceMarketplace.Contracts.Messaging;

public sealed record EnsureConversationThreadRequest(
    string RelatedEntityType,
    string RelatedEntityId,
    string[] ParticipantIds,
    ConversationParticipantRequest[]? Participants = null,
    string? Subject = null,
    string? ContextSummary = null);

public sealed record ConversationParticipantRequest(
    string UserId,
    string DisplayName,
    string Role);

public sealed record ConversationParticipantResponse(
    string UserId,
    string DisplayName,
    string Role);

public sealed record ConversationThreadResponse(
    string ThreadId,
    string RelatedEntityType,
    string RelatedEntityId,
    string[] ParticipantIds,
    string Status,
    string? LastMessagePreview,
    DateTime CreatedUtc,
    DateTime UpdatedUtc,
    ConversationParticipantResponse[]? Participants = null,
    string? Subject = null,
    string? ContextSummary = null,
    int UnreadCount = 0);

public sealed record ConversationSummaryResponse(
    string ThreadId,
    string RelatedEntityType,
    string RelatedEntityId,
    string Status,
    string? Subject,
    string? ContextSummary,
    string? LastMessagePreview,
    DateTime UpdatedUtc,
    ConversationParticipantResponse[] Participants,
    int UnreadCount);

public sealed record SendConversationMessageRequest(
    string Body,
    string IdempotencyKey);

public sealed record AddSystemMessageRequest(
    string Body,
    string SystemCode,
    string IdempotencyKey);

public sealed record ConversationMessageResponse(
    string Id,
    string ThreadId,
    string SenderUserId,
    string Body,
    string State,
    DateTime CreatedUtc,
    DateTime? DeliveredUtc,
    string Kind = "User",
    string? SystemCode = null);

public sealed record ConversationUnreadCountResponse(
    string UserId,
    int Count);
