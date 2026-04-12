namespace ServiceMarketplace.Contracts.Messaging;

public sealed record EnsureConversationThreadRequest(
    string RelatedEntityType,
    string RelatedEntityId,
    string[] ParticipantIds);

public sealed record ConversationThreadResponse(
    string ThreadId,
    string RelatedEntityType,
    string RelatedEntityId,
    string[] ParticipantIds,
    string Status,
    string? LastMessagePreview,
    DateTime CreatedUtc,
    DateTime UpdatedUtc);

public sealed record SendConversationMessageRequest(
    string Body,
    string IdempotencyKey);

public sealed record ConversationMessageResponse(
    string Id,
    string ThreadId,
    string SenderUserId,
    string Body,
    string State,
    DateTime CreatedUtc,
    DateTime? DeliveredUtc);
