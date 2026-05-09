using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.Messaging.Domain;

public sealed class ConversationThread
{
    private readonly List<ConversationParticipant> participants;

    private ConversationThread(
        string id,
        string relatedEntityType,
        string relatedEntityId,
        IReadOnlyCollection<ConversationParticipant> participants,
        ThreadStatus status,
        DateTime createdUtc,
        DateTime updatedUtc,
        string? lastMessagePreview,
        string? subject,
        string? contextSummary)
    {
        Id = id;
        RelatedEntityType = relatedEntityType;
        RelatedEntityId = relatedEntityId;
        this.participants = participants.ToList();
        Status = status;
        CreatedUtc = createdUtc;
        UpdatedUtc = updatedUtc;
        LastMessagePreview = lastMessagePreview;
        Subject = subject;
        ContextSummary = contextSummary;
    }

    public string Id { get; }
    public string RelatedEntityType { get; }
    public string RelatedEntityId { get; }
    public IReadOnlyCollection<string> ParticipantIds => participants.Select(participant => participant.UserId).ToArray();
    public IReadOnlyCollection<ConversationParticipant> Participants => participants;
    public ThreadStatus Status { get; private set; }
    public string? LastMessagePreview { get; private set; }
    public string? Subject { get; private set; }
    public string? ContextSummary { get; private set; }
    public DateTime CreatedUtc { get; }
    public DateTime UpdatedUtc { get; private set; }

    public static Result<ConversationThread> Create(
        string id,
        string relatedEntityType,
        string relatedEntityId,
        IEnumerable<string> participantIds,
        DateTime createdUtc)
        => Create(
            id,
            relatedEntityType,
            relatedEntityId,
            participantIds.Select(participantId => new ConversationParticipant(participantId, participantId, ParticipantRole.Member)),
            createdUtc,
            null,
            null);

    public static Result<ConversationThread> Create(
        string id,
        string relatedEntityType,
        string relatedEntityId,
        IEnumerable<ConversationParticipant> participants,
        DateTime createdUtc,
        string? subject,
        string? contextSummary)
    {
        if (new[] { id, relatedEntityType, relatedEntityId }.Any(string.IsNullOrWhiteSpace))
        {
            return Result<ConversationThread>.Failure(new Error("messaging.conversation_thread.required", "Conversation metadata is incomplete."));
        }

        if (createdUtc.Kind != DateTimeKind.Utc)
        {
            return Result<ConversationThread>.Failure(new Error("messaging.conversation_thread.created_utc_required", "Conversation timestamps must use UTC."));
        }

        var distinctParticipants = NormalizeParticipants(participants);
        if (distinctParticipants.Length < 2)
        {
            return Result<ConversationThread>.Failure(new Error("messaging.conversation_thread.participants_required", "A conversation requires at least two participants."));
        }

        return Result<ConversationThread>.Success(new ConversationThread(
            id.Trim(),
            relatedEntityType.Trim(),
            relatedEntityId.Trim(),
            distinctParticipants,
            ThreadStatus.Active,
            createdUtc,
            createdUtc,
            null,
            CleanOptional(subject),
            CleanOptional(contextSummary)));
    }

    public Result RecordMessage(Message message)
    {
        if (!HasParticipant(message.SenderUserId) && message.Kind == MessageKind.User)
        {
            return Result.Failure(new Error("messaging.message.sender_not_participant", "Only conversation participants can send user messages."));
        }

        return RecordMessage(message.Body, message.CreatedUtc);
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

    public Result EnsureCanAcceptUserMessage(string senderUserId)
    {
        if (Status != ThreadStatus.Active)
        {
            return Result.Failure(new Error("messaging.conversation_thread.inactive", "Messages can only be sent to active conversations."));
        }

        return HasParticipant(senderUserId)
            ? Result.Success()
            : Result.Failure(new Error("messaging.conversation_thread.forbidden", "The current user is not a participant in the requested conversation."));
    }

    public bool HasParticipant(string userId)
        => participants.Any(participant => string.Equals(participant.UserId, userId, StringComparison.OrdinalIgnoreCase));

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

    public Result Close(DateTime closedUtc)
    {
        if (closedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("messaging.conversation_thread.close_utc_required", "Conversation close operations must use UTC."));
        }

        Status = ThreadStatus.Closed;
        UpdatedUtc = closedUtc;
        return Result.Success();
    }

    public static ConversationThread Rehydrate(
        string id,
        string relatedEntityType,
        string relatedEntityId,
        IEnumerable<ConversationParticipant> participants,
        ThreadStatus status,
        DateTime createdUtc,
        DateTime updatedUtc,
        string? lastMessagePreview,
        string? subject,
        string? contextSummary)
        => new(
            id,
            relatedEntityType,
            relatedEntityId,
            NormalizeParticipants(participants),
            status,
            EnsureUtc(createdUtc),
            EnsureUtc(updatedUtc),
            CleanOptional(lastMessagePreview),
            CleanOptional(subject),
            CleanOptional(contextSummary));

    private static ConversationParticipant[] NormalizeParticipants(IEnumerable<ConversationParticipant> participants)
        => participants
            .Where(participant => !string.IsNullOrWhiteSpace(participant.UserId))
            .GroupBy(participant => participant.UserId.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First().Normalize())
            .ToArray();

    private static string? CleanOptional(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static DateTime EnsureUtc(DateTime value)
        => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}

public sealed class Message
{
    private Message(
        string id,
        string threadId,
        string senderUserId,
        string body,
        string idempotencyKey,
        MessageKind kind,
        string? systemCode,
        MessageState state,
        DateTime createdUtc,
        DateTime? deliveredUtc)
    {
        Id = id;
        ThreadId = threadId;
        SenderUserId = senderUserId;
        Body = body;
        IdempotencyKey = idempotencyKey;
        Kind = kind;
        SystemCode = systemCode;
        State = state;
        CreatedUtc = createdUtc;
        DeliveredUtc = deliveredUtc;
    }

    public string Id { get; }
    public string ThreadId { get; }
    public string SenderUserId { get; }
    public string Body { get; }
    public string IdempotencyKey { get; }
    public MessageKind Kind { get; }
    public string? SystemCode { get; }
    public MessageState State { get; private set; }
    public DateTime CreatedUtc { get; }
    public DateTime? DeliveredUtc { get; private set; }

    public static Result<Message> Create(string id, string threadId, string senderUserId, string body, string idempotencyKey, DateTime createdUtc)
        => Create(id, threadId, senderUserId, body, idempotencyKey, MessageKind.User, null, createdUtc);

    public static Result<Message> CreateSystem(string id, string threadId, string body, string systemCode, string idempotencyKey, DateTime createdUtc)
        => Create(id, threadId, "system", body, idempotencyKey, MessageKind.System, systemCode, createdUtc);

    public static Result<Message> Create(
        string id,
        string threadId,
        string senderUserId,
        string body,
        string idempotencyKey,
        MessageKind kind,
        string? systemCode,
        DateTime createdUtc)
    {
        if (new[] { id, threadId, senderUserId, body, idempotencyKey }.Any(string.IsNullOrWhiteSpace))
        {
            return Result<Message>.Failure(new Error("messaging.message.required", "Message metadata is incomplete."));
        }

        if (createdUtc.Kind != DateTimeKind.Utc)
        {
            return Result<Message>.Failure(new Error("messaging.message.created_utc_required", "Message timestamps must use UTC."));
        }

        if (kind == MessageKind.User && string.IsNullOrWhiteSpace(body.Trim()))
        {
            return Result<Message>.Failure(new Error("messaging.message.body_required", "User messages cannot be empty."));
        }

        if (kind == MessageKind.System && string.IsNullOrWhiteSpace(systemCode))
        {
            return Result<Message>.Failure(new Error("messaging.message.system_code_required", "System messages require a system code."));
        }

        return Result<Message>.Success(new Message(
            id.Trim(),
            threadId.Trim(),
            senderUserId.Trim(),
            body.Trim(),
            idempotencyKey.Trim(),
            kind,
            string.IsNullOrWhiteSpace(systemCode) ? null : systemCode.Trim(),
            MessageState.Queued,
            createdUtc,
            null));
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

    public static Message Rehydrate(
        string id,
        string threadId,
        string senderUserId,
        string body,
        string idempotencyKey,
        MessageKind kind,
        string? systemCode,
        MessageState state,
        DateTime createdUtc,
        DateTime? deliveredUtc)
        => new(id, threadId, senderUserId, body, idempotencyKey, kind, systemCode, state, EnsureUtc(createdUtc), deliveredUtc.HasValue ? EnsureUtc(deliveredUtc.Value) : null);

    private static DateTime EnsureUtc(DateTime value)
        => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}

public sealed class ConversationReadState
{
    private ConversationReadState(string threadId, string participantUserId, DateTime? lastReadMessageCreatedUtc, int unreadCount, DateTime updatedUtc)
    {
        ThreadId = threadId;
        ParticipantUserId = participantUserId;
        LastReadMessageCreatedUtc = lastReadMessageCreatedUtc;
        UnreadCount = unreadCount;
        UpdatedUtc = updatedUtc;
    }

    public string ThreadId { get; }
    public string ParticipantUserId { get; }
    public DateTime? LastReadMessageCreatedUtc { get; private set; }
    public int UnreadCount { get; private set; }
    public DateTime UpdatedUtc { get; private set; }

    public static Result<ConversationReadState> Create(string threadId, string participantUserId, DateTime createdUtc)
    {
        if (new[] { threadId, participantUserId }.Any(string.IsNullOrWhiteSpace))
        {
            return Result<ConversationReadState>.Failure(new Error("messaging.read_state.required", "Read state metadata is incomplete."));
        }

        if (createdUtc.Kind != DateTimeKind.Utc)
        {
            return Result<ConversationReadState>.Failure(new Error("messaging.read_state.utc_required", "Read state timestamps must use UTC."));
        }

        return Result<ConversationReadState>.Success(new ConversationReadState(threadId.Trim(), participantUserId.Trim(), null, 0, createdUtc));
    }

    public void RecordDeliveredMessage(Message message, DateTime updatedUtc)
    {
        if (!string.Equals(message.SenderUserId, ParticipantUserId, StringComparison.OrdinalIgnoreCase))
        {
            UnreadCount++;
        }

        UpdatedUtc = EnsureUtc(updatedUtc);
    }

    public void MarkReadThrough(DateTime messageCreatedUtc, DateTime readUtc)
    {
        LastReadMessageCreatedUtc = EnsureUtc(messageCreatedUtc);
        UnreadCount = 0;
        UpdatedUtc = EnsureUtc(readUtc);
    }

    public static ConversationReadState Rehydrate(string threadId, string participantUserId, DateTime? lastReadMessageCreatedUtc, int unreadCount, DateTime updatedUtc)
        => new(threadId, participantUserId, lastReadMessageCreatedUtc.HasValue ? EnsureUtc(lastReadMessageCreatedUtc.Value) : null, Math.Max(0, unreadCount), EnsureUtc(updatedUtc));

    private static DateTime EnsureUtc(DateTime value)
        => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}

public sealed record ConversationParticipant(string UserId, string DisplayName, ParticipantRole Role)
{
    internal ConversationParticipant Normalize()
        => new(UserId.Trim(), string.IsNullOrWhiteSpace(DisplayName) ? UserId.Trim() : DisplayName.Trim(), Role);
}

public enum ParticipantRole
{
    Member = 1,
    Customer = 2,
    Professional = 3,
    Support = 4,
    PlatformAdmin = 5
}

public enum ThreadStatus
{
    Active = 1,
    Archived = 2,
    Closed = 3
}

public enum MessageKind
{
    User = 1,
    System = 2,
    Operational = 3
}

public enum MessageState
{
    Queued = 1,
    Delivered = 2,
    Failed = 3
}
