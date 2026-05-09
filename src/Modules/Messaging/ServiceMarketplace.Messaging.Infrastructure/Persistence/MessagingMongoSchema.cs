using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using ServiceMarketplace.Messaging.Domain;
using ServiceMarketplace.SharedKernel.Diagnostics;

namespace ServiceMarketplace.Messaging.Infrastructure.Persistence;

public static class MessagingMongoSchema
{
    public static string ConversationThreads(string prefix) => $"{prefix}_conversation_threads";
    public static string Messages(string prefix) => $"{prefix}_messages";
    public static string ConversationReadStates(string prefix) => $"{prefix}_conversation_read_states";
    public static string BootstrapState(string prefix) => $"{prefix}_bootstrap_state";

    public static IReadOnlyCollection<CreateIndexModel<ConversationThreadDocument>> BuildConversationThreadIndexes() =>
    [
        new CreateIndexModel<ConversationThreadDocument>(Builders<ConversationThreadDocument>.IndexKeys.Ascending("ParticipantIds").Descending(document => document.UpdatedUtc), new CreateIndexOptions { Name = "ix_messaging_conversation_threads_participant_updated_utc" }),
        new CreateIndexModel<ConversationThreadDocument>(Builders<ConversationThreadDocument>.IndexKeys.Ascending(document => document.RelatedEntityType).Ascending(document => document.RelatedEntityId), new CreateIndexOptions { Unique = true, Name = "ux_messaging_conversation_threads_related_entity" })
    ];

    public static IReadOnlyCollection<CreateIndexModel<MessageDocument>> BuildMessageIndexes() =>
    [
        new CreateIndexModel<MessageDocument>(Builders<MessageDocument>.IndexKeys.Ascending(document => document.ThreadId).Descending(document => document.CreatedUtc), new CreateIndexOptions { Name = "ix_messaging_messages_thread_created_utc" }),
        new CreateIndexModel<MessageDocument>(Builders<MessageDocument>.IndexKeys.Ascending(document => document.ThreadId).Ascending(document => document.IdempotencyKey), new CreateIndexOptions { Unique = true, Name = "ux_messaging_messages_thread_idempotency_key" })
    ];

    public static IReadOnlyCollection<CreateIndexModel<ConversationReadStateDocument>> BuildConversationReadStateIndexes() =>
    [
        new CreateIndexModel<ConversationReadStateDocument>(
            Builders<ConversationReadStateDocument>.IndexKeys.Ascending(document => document.ThreadId).Ascending(document => document.ParticipantUserId),
            new CreateIndexOptions { Unique = true, Name = "ux_messaging_read_states_thread_participant" }),
        new CreateIndexModel<ConversationReadStateDocument>(
            Builders<ConversationReadStateDocument>.IndexKeys.Ascending(document => document.ParticipantUserId).Descending(document => document.UnreadCount),
            new CreateIndexOptions { Name = "ix_messaging_read_states_participant_unread" })
    ];

    public static CreateIndexModel<ModuleBootstrapStateDocument> BuildBootstrapStateIndex(string prefix) =>
        new(Builders<ModuleBootstrapStateDocument>.IndexKeys.Ascending(document => document.ModuleName), new CreateIndexOptions { Unique = true, Name = $"ux_{prefix}_bootstrap_state_module_name" });
}

public sealed class ConversationThreadDocument
{
    [BsonId]
    public string Id { get; set; } = string.Empty;
    public string RelatedEntityType { get; set; } = string.Empty;
    public string RelatedEntityId { get; set; } = string.Empty;
    public List<string> ParticipantIds { get; set; } = [];
    public List<ConversationParticipantDocument> Participants { get; set; } = [];
    public ThreadStatus Status { get; set; }
    public string? LastMessagePreview { get; set; }
    public string? Subject { get; set; }
    public string? ContextSummary { get; set; }
    public DateTime CreatedUtc { get; set; }
    public DateTime UpdatedUtc { get; set; }
}

public sealed class ConversationParticipantDocument
{
    public string UserId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public ParticipantRole Role { get; set; }
}

public sealed class MessageDocument
{
    [BsonId]
    public string Id { get; set; } = string.Empty;
    public string ThreadId { get; set; } = string.Empty;
    public string SenderUserId { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string IdempotencyKey { get; set; } = string.Empty;
    public MessageKind Kind { get; set; }
    public string? SystemCode { get; set; }
    public MessageState State { get; set; }
    public DateTime CreatedUtc { get; set; }
    public DateTime? DeliveredUtc { get; set; }
}

public sealed class ConversationReadStateDocument
{
    [BsonId]
    public string Id { get; set; } = string.Empty;
    public string ThreadId { get; set; } = string.Empty;
    public string ParticipantUserId { get; set; } = string.Empty;
    public DateTime? LastReadMessageCreatedUtc { get; set; }
    public int UnreadCount { get; set; }
    public DateTime UpdatedUtc { get; set; }
}
