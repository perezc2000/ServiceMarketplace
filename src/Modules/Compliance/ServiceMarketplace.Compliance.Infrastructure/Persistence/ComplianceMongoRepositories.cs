using Microsoft.Extensions.Options;
using MongoDB.Driver;
using ServiceMarketplace.Compliance.Application.Abstractions;
using ServiceMarketplace.Compliance.Domain;
using ServiceMarketplace.SharedKernel.Configuration;

namespace ServiceMarketplace.Compliance.Infrastructure.Persistence;

public sealed class MongoAuditEntryRepository(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : IAuditEntryRepository
{
    private IMongoCollection<AuditEntryDocument> Collection => database.GetCollection<AuditEntryDocument>(ComplianceMongoSchema.AuditEntries(mongoOptions.Value.CollectionPrefix));
    public Task AppendAsync(AuditEntry entry, CancellationToken cancellationToken) => Collection.InsertOneAsync(Map(entry), cancellationToken: cancellationToken);
    public async Task<IReadOnlyList<AuditEntry>> ListForAggregateAsync(string aggregateType, string aggregateId, CancellationToken cancellationToken) => (await Collection.Find(document => document.AggregateType == aggregateType && document.AggregateId == aggregateId).SortByDescending(document => document.OccurredUtc).ToListAsync(cancellationToken)).Select(Map).ToList();
    public async Task<IReadOnlyList<AuditEntry>> ListByCorrelationIdAsync(string correlationId, CancellationToken cancellationToken) => (await Collection.Find(document => document.CorrelationId == correlationId).SortByDescending(document => document.OccurredUtc).ToListAsync(cancellationToken)).Select(Map).ToList();
    private static AuditEntry Map(AuditEntryDocument document) => AuditEntry.Create(document.Id, document.AggregateType, document.AggregateId, document.Action, document.ActorUserId, document.CorrelationId, document.Metadata, EnsureUtc(document.OccurredUtc)).Value!;
    private static AuditEntryDocument Map(AuditEntry entry) => new() { Id = entry.Id, AggregateType = entry.AggregateType, AggregateId = entry.AggregateId, Action = entry.Action, ActorUserId = entry.ActorUserId, CorrelationId = entry.CorrelationId, Metadata = entry.Metadata.ToDictionary(), OccurredUtc = EnsureUtc(entry.OccurredUtc) };
    private static DateTime EnsureUtc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}
