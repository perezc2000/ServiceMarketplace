using ServiceMarketplace.Parties.Domain;

namespace ServiceMarketplace.Parties.Application.Abstractions;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(string userId, CancellationToken cancellationToken);
    Task<User?> GetByNormalizedEmailAsync(string normalizedEmail, CancellationToken cancellationToken);
    Task<IReadOnlyList<User>> GetByIdsAsync(IEnumerable<string> userIds, CancellationToken cancellationToken);
    Task SaveAsync(User user, CancellationToken cancellationToken);
}

public interface ICustomerProfileRepository
{
    Task<CustomerProfile?> GetByIdAsync(string profileId, CancellationToken cancellationToken);
    Task<CustomerProfile?> GetByUserIdAsync(string userId, CancellationToken cancellationToken);
    Task SaveAsync(CustomerProfile profile, CancellationToken cancellationToken);
}

public interface IProviderProfileRepository
{
    Task<ProviderProfile?> GetByIdAsync(string profileId, CancellationToken cancellationToken);
    Task<ProviderProfile?> GetByUserIdAsync(string userId, CancellationToken cancellationToken);
    Task<ProviderProfile?> GetByPublicSlugAsync(string publicSlug, CancellationToken cancellationToken);
    Task<IReadOnlyList<ProviderProfile>> ListVisibleByCoverageZoneAsync(string coverageZoneCode, CancellationToken cancellationToken);
    Task<IReadOnlyList<ProviderProfile>> ListPendingReviewAsync(CancellationToken cancellationToken);
    Task SaveAsync(ProviderProfile profile, CancellationToken cancellationToken);
}

public interface IUploadedDocumentRepository
{
    Task<UploadedDocument?> GetByIdAsync(string documentId, CancellationToken cancellationToken);
    Task<IReadOnlyList<UploadedDocument>> GetByIdsAsync(IEnumerable<string> documentIds, CancellationToken cancellationToken);
    Task<IReadOnlyList<UploadedDocument>> ListByOwnerAsync(string ownerPartyId, CancellationToken cancellationToken);
    Task SaveAsync(UploadedDocument document, CancellationToken cancellationToken);
}

public interface IPartyCommandIdempotencyRepository
{
    Task<PartyCommandIdempotencyRecord?> GetAsync(string operationName, string idempotencyKey, CancellationToken cancellationToken);
    Task<bool> TryStartAsync(string operationName, string idempotencyKey, string requestHash, DateTime startedUtc, CancellationToken cancellationToken);
    Task CompleteAsync(string operationName, string idempotencyKey, PartyCommandIdempotencyState state, int responseStatusCode, string responsePayload, DateTime completedUtc, CancellationToken cancellationToken);
}

public sealed record PartyCommandIdempotencyRecord(
    string OperationName,
    string IdempotencyKey,
    string RequestHash,
    PartyCommandIdempotencyState State,
    int ResponseStatusCode,
    string ResponsePayload,
    DateTime CreatedUtc,
    DateTime UpdatedUtc);

public enum PartyCommandIdempotencyState
{
    Pending = 1,
    Succeeded = 2,
    Failed = 3
}
