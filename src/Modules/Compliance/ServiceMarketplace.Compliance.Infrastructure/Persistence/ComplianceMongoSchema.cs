using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using ServiceMarketplace.SharedKernel.Diagnostics;

namespace ServiceMarketplace.Compliance.Infrastructure.Persistence;

public static class ComplianceMongoSchema
{
    public static string AuditEntries(string prefix) => $"{prefix}_audit_entries";
    public static string BootstrapState(string prefix) => $"{prefix}_bootstrap_state";

    public static IReadOnlyCollection<CreateIndexModel<AuditEntryDocument>> BuildAuditEntryIndexes() =>
    [
        new CreateIndexModel<AuditEntryDocument>(Builders<AuditEntryDocument>.IndexKeys.Ascending(document => document.AggregateType).Ascending(document => document.AggregateId).Descending(document => document.OccurredUtc), new CreateIndexOptions { Name = "ix_compliance_audit_entries_aggregate_occurred_utc" }),
        new CreateIndexModel<AuditEntryDocument>(Builders<AuditEntryDocument>.IndexKeys.Ascending(document => document.CorrelationId).Descending(document => document.OccurredUtc), new CreateIndexOptions { Name = "ix_compliance_audit_entries_correlation_occurred_utc" }),
        new CreateIndexModel<AuditEntryDocument>(Builders<AuditEntryDocument>.IndexKeys.Ascending(document => document.ActorUserId).Descending(document => document.OccurredUtc), new CreateIndexOptions { Name = "ix_compliance_audit_entries_actor_occurred_utc" })
    ];

    public static CreateIndexModel<ModuleBootstrapStateDocument> BuildBootstrapStateIndex(string prefix) => new(Builders<ModuleBootstrapStateDocument>.IndexKeys.Ascending(document => document.ModuleName), new CreateIndexOptions { Unique = true, Name = $"ux_{prefix}_bootstrap_state_module_name" });
}

public sealed class AuditEntryDocument { [BsonId] public string Id { get; set; } = string.Empty; public string AggregateType { get; set; } = string.Empty; public string AggregateId { get; set; } = string.Empty; public string Action { get; set; } = string.Empty; public string ActorUserId { get; set; } = string.Empty; public string CorrelationId { get; set; } = string.Empty; public Dictionary<string, string> Metadata { get; set; } = []; public DateTime OccurredUtc { get; set; } }
