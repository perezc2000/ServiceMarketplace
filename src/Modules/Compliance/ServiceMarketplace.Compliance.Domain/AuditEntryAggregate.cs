using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.Compliance.Domain;

public sealed class AuditEntry
{
    private AuditEntry(string id, string aggregateType, string aggregateId, string action, string actorUserId, string correlationId, IReadOnlyDictionary<string, string> metadata, DateTime occurredUtc)
    {
        Id = id;
        AggregateType = aggregateType;
        AggregateId = aggregateId;
        Action = action;
        ActorUserId = actorUserId;
        CorrelationId = correlationId;
        Metadata = metadata;
        OccurredUtc = occurredUtc;
    }

    public string Id { get; }
    public string AggregateType { get; }
    public string AggregateId { get; }
    public string Action { get; }
    public string ActorUserId { get; }
    public string CorrelationId { get; }
    public IReadOnlyDictionary<string, string> Metadata { get; }
    public DateTime OccurredUtc { get; }

    public static Result<AuditEntry> Create(string id, string aggregateType, string aggregateId, string action, string actorUserId, string correlationId, IReadOnlyDictionary<string, string>? metadata, DateTime occurredUtc)
    {
        if (new[] { id, aggregateType, aggregateId, action, actorUserId, correlationId }.Any(string.IsNullOrWhiteSpace))
        {
            return Result<AuditEntry>.Failure(new Error("compliance.audit_entry.required", "Audit entry metadata is incomplete."));
        }

        if (occurredUtc.Kind != DateTimeKind.Utc)
        {
            return Result<AuditEntry>.Failure(new Error("compliance.audit_entry.occurred_utc_required", "Audit timestamps must use UTC."));
        }

        return Result<AuditEntry>.Success(new AuditEntry(id.Trim(), aggregateType.Trim(), aggregateId.Trim(), action.Trim(), actorUserId.Trim(), correlationId.Trim(), metadata ?? new Dictionary<string, string>(), occurredUtc));
    }
}

