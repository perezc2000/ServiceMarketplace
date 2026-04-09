using ServiceMarketplace.Compliance.Domain;

namespace ServiceMarketplace.Compliance.Application.Abstractions;

public interface IAuditEntryRepository
{
    Task AppendAsync(AuditEntry entry, CancellationToken cancellationToken);
    Task<IReadOnlyList<AuditEntry>> ListForAggregateAsync(string aggregateType, string aggregateId, CancellationToken cancellationToken);
    Task<IReadOnlyList<AuditEntry>> ListByCorrelationIdAsync(string correlationId, CancellationToken cancellationToken);
}
