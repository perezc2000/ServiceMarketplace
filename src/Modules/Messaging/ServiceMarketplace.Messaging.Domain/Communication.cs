using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.Messaging.Domain;

public sealed class ConversationThread
{
    private readonly HashSet<string> participantIds = new(StringComparer.OrdinalIgnoreCase);

    private ConversationThread(string id, string relatedEntityType, string relatedEntityId, IEnumerable<string> participantIds, ThreadStatus status, DateTime createdUtc, DateTime updatedUtc, string? lastMessagePreview)
    {
        Id = id;
        RelatedEntityType = relatedEntityType;
        RelatedEntityId = relatedEntityId;
        this.participantIds.UnionWith(participantIds);
        Status = status;
        CreatedUtc = createdUtc;
        UpdatedUtc = updatedUtc;
        LastMessagePreview = lastMessagePreview;
    }

    public string Id { get; }
    public string RelatedEntityType { get; }
    public string RelatedEntityId { get; }
    public IReadOnlyCollection<string> ParticipantIds => participantIds;
    public ThreadStatus Status { get; private set; }
    public string? LastMessagePreview { get; private set; }
    public DateTime CreatedUtc { get; }
    public DateTime UpdatedUtc { get; private set; }

    public static Result<ConversationThread> Create(string id, string relatedEntityType, string relatedEntityId, IEnumerable<string> participantIds, DateTime createdUtc)
    {
        if (new[] { id, relatedEntityType, relatedEntityId }.Any(string.IsNullOrWhiteSpace))
        {
            return Result<ConversationThread>.Failure(new Error("messaging.conversation_thread.required", "Conversation metadata is incomplete."));
        }

        if (createdUtc.Kind != DateTimeKind.Utc)
        {
            return Result<ConversationThread>.Failure(new Error("messaging.conversation_thread.created_utc_required", "Conversation timestamps must use UTC."));
        }

        var distinctParticipants = participantIds.Where(value => !string.IsNullOrWhiteSpace(value)).Select(value => value.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (distinctParticipants.Length < 2)
        {
            return Result<ConversationThread>.Failure(new Error("messaging.conversation_thread.participants_required", "A conversation requires at least two participants."));
        }

        return Result<ConversationThread>.Success(new ConversationThread(id.Trim(), relatedEntityType.Trim(), relatedEntityId.Trim(), distinctParticipants, ThreadStatus.Active, createdUtc, createdUtc, null));
    }

    public Result RecordMessage(string preview, DateTime messageUtc)
    {
        if (messageUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("messaging.conversation_thread.message_utc_required", "Conversation updates must use UTC."));
        }

        LastMessagePreview = string.IsNullOrWhiteSpace(preview) ? null : preview.Trim();
        UpdatedUtc = messageUtc;
        return Result.Success();
    }

    public Result Archive(DateTime archivedUtc)
    {
        if (archivedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("messaging.conversation_thread.archive_utc_required", "Conversation archive operations must use UTC."));
        }

        Status = ThreadStatus.Archived;
        UpdatedUtc = archivedUtc;
        return Result.Success();
    }
}

public sealed class Message
{
    private Message(string id, string threadId, string senderUserId, string body, string idempotencyKey, MessageState state, DateTime createdUtc, DateTime? deliveredUtc)
    {
        Id = id;
        ThreadId = threadId;
        SenderUserId = senderUserId;
        Body = body;
        IdempotencyKey = idempotencyKey;
        State = state;
        CreatedUtc = createdUtc;
        DeliveredUtc = deliveredUtc;
    }

    public string Id { get; }
    public string ThreadId { get; }
    public string SenderUserId { get; }
    public string Body { get; }
    public string IdempotencyKey { get; }
    public MessageState State { get; private set; }
    public DateTime CreatedUtc { get; }
    public DateTime? DeliveredUtc { get; private set; }

    public static Result<Message> Create(string id, string threadId, string senderUserId, string body, string idempotencyKey, DateTime createdUtc)
    {
        if (new[] { id, threadId, senderUserId, body, idempotencyKey }.Any(string.IsNullOrWhiteSpace))
        {
            return Result<Message>.Failure(new Error("messaging.message.required", "Message metadata is incomplete."));
        }

        if (createdUtc.Kind != DateTimeKind.Utc)
        {
            return Result<Message>.Failure(new Error("messaging.message.created_utc_required", "Message timestamps must use UTC."));
        }

        return Result<Message>.Success(new Message(id.Trim(), threadId.Trim(), senderUserId.Trim(), body.Trim(), idempotencyKey.Trim(), MessageState.Queued, createdUtc, null));
    }

    public Result MarkDelivered(DateTime deliveredUtc)
    {
        if (deliveredUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("messaging.message.delivered_utc_required", "Message delivery timestamps must use UTC."));
        }

        State = MessageState.Delivered;
        DeliveredUtc = deliveredUtc;
        return Result.Success();
    }

    public Result MarkFailed(DateTime failedUtc)
    {
        if (failedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("messaging.message.failed_utc_required", "Message failure timestamps must use UTC."));
        }

        State = MessageState.Failed;
        return Result.Success();
    }
}

public enum ThreadStatus
{
    Active = 1,
    Archived = 2
}

public enum MessageState
{
    Queued = 1,
    Delivered = 2,
    Failed = 3
}
