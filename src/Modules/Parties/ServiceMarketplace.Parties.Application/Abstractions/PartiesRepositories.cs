using ServiceMarketplace.Parties.Domain;

namespace ServiceMarketplace.Parties.Application.Abstractions;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(string userId, CancellationToken cancellationToken);
    Task<User?> GetByNormalizedEmailAsync(string normalizedEmail, CancellationToken cancellationToken);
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
    Task SaveAsync(ProviderProfile profile, CancellationToken cancellationToken);
}

public interface IUploadedDocumentRepository
{
    Task<UploadedDocument?> GetByIdAsync(string documentId, CancellationToken cancellationToken);
    Task<IReadOnlyList<UploadedDocument>> ListByOwnerAsync(string ownerPartyId, CancellationToken cancellationToken);
    Task SaveAsync(UploadedDocument document, CancellationToken cancellationToken);
}
