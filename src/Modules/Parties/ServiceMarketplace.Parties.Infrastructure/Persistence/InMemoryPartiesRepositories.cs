using System.Collections.Concurrent;
using ServiceMarketplace.Parties.Application.Abstractions;
using ServiceMarketplace.Parties.Domain;

namespace ServiceMarketplace.Parties.Infrastructure.Persistence;

public sealed class InMemoryUserRepository : IUserRepository
{
    private readonly ConcurrentDictionary<string, User> usersById = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, string> userIdsByNormalizedEmail = new(StringComparer.OrdinalIgnoreCase);

    public Task<User?> GetByIdAsync(string userId, CancellationToken cancellationToken)
        => Task.FromResult(usersById.TryGetValue(userId, out var user) ? user : null);

    public Task<User?> GetByNormalizedEmailAsync(string normalizedEmail, CancellationToken cancellationToken)
        => Task.FromResult(userIdsByNormalizedEmail.TryGetValue(normalizedEmail.Trim().ToUpperInvariant(), out var userId) && usersById.TryGetValue(userId, out var user) ? user : null);

    public Task<IReadOnlyList<User>> GetByIdsAsync(IEnumerable<string> userIds, CancellationToken cancellationToken)
    {
        var users = userIds.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(id => usersById.TryGetValue(id, out var user) ? user : null)
            .Where(user => user is not null)
            .Cast<User>()
            .ToArray();

        return Task.FromResult<IReadOnlyList<User>>(users);
    }

    public Task SaveAsync(User user, CancellationToken cancellationToken)
    {
        usersById[user.Id] = user;
        userIdsByNormalizedEmail[user.NormalizedEmail] = user.Id;
        return Task.CompletedTask;
    }
}

public sealed class InMemoryCustomerProfileRepository : ICustomerProfileRepository
{
    private readonly ConcurrentDictionary<string, CustomerProfile> profilesById = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, string> profileIdsByUserId = new(StringComparer.OrdinalIgnoreCase);

    public Task<CustomerProfile?> GetByIdAsync(string profileId, CancellationToken cancellationToken)
        => Task.FromResult(profilesById.TryGetValue(profileId, out var profile) ? profile : null);

    public Task<CustomerProfile?> GetByUserIdAsync(string userId, CancellationToken cancellationToken)
        => Task.FromResult(profileIdsByUserId.TryGetValue(userId, out var profileId) && profilesById.TryGetValue(profileId, out var profile) ? profile : null);

    public Task SaveAsync(CustomerProfile profile, CancellationToken cancellationToken)
    {
        profilesById[profile.Id] = profile;
        profileIdsByUserId[profile.UserId] = profile.Id;
        return Task.CompletedTask;
    }
}

public sealed class InMemoryProviderProfileRepository : IProviderProfileRepository
{
    private readonly ConcurrentDictionary<string, ProviderProfile> profilesById = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, string> profileIdsByUserId = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, string> profileIdsBySlug = new(StringComparer.OrdinalIgnoreCase);

    public Task<ProviderProfile?> GetByIdAsync(string profileId, CancellationToken cancellationToken)
        => Task.FromResult(profilesById.TryGetValue(profileId, out var profile) ? profile : null);

    public Task<ProviderProfile?> GetByUserIdAsync(string userId, CancellationToken cancellationToken)
        => Task.FromResult(profileIdsByUserId.TryGetValue(userId, out var profileId) && profilesById.TryGetValue(profileId, out var profile) ? profile : null);

    public Task<ProviderProfile?> GetByPublicSlugAsync(string publicSlug, CancellationToken cancellationToken)
        => Task.FromResult(profileIdsBySlug.TryGetValue(publicSlug.Trim().ToLowerInvariant(), out var profileId) && profilesById.TryGetValue(profileId, out var profile) ? profile : null);

    public Task<IReadOnlyList<ProviderProfile>> ListVisibleByCoverageZoneAsync(string coverageZoneCode, CancellationToken cancellationToken)
    {
        var profiles = profilesById.Values
            .Where(profile => profile.IsPubliclyVisible && profile.CoverageZones.Any(zone => string.Equals(zone.ZoneCode, coverageZoneCode.Trim().ToUpperInvariant(), StringComparison.OrdinalIgnoreCase)))
            .OrderBy(profile => profile.PublicDisplayName, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return Task.FromResult<IReadOnlyList<ProviderProfile>>(profiles);
    }

    public Task<IReadOnlyList<ProviderProfile>> ListPendingReviewAsync(CancellationToken cancellationToken)
    {
        var profiles = profilesById.Values
            .Where(profile => profile.Verification.SubmittedUtc is not null && profile.Verification.Status is ProviderVerificationStatus.Pending or ProviderVerificationStatus.UnderReview or ProviderVerificationStatus.Rejected)
            .OrderBy(profile => profile.Verification.SubmittedUtc)
            .ToArray();

        return Task.FromResult<IReadOnlyList<ProviderProfile>>(profiles);
    }

    public Task SaveAsync(ProviderProfile profile, CancellationToken cancellationToken)
    {
        profilesById[profile.Id] = profile;
        profileIdsByUserId[profile.UserId] = profile.Id;
        profileIdsBySlug[profile.PublicSlug] = profile.Id;
        return Task.CompletedTask;
    }
}

public sealed class InMemoryUploadedDocumentRepository : IUploadedDocumentRepository
{
    private readonly ConcurrentDictionary<string, UploadedDocument> documentsById = new(StringComparer.OrdinalIgnoreCase);

    public Task<UploadedDocument?> GetByIdAsync(string documentId, CancellationToken cancellationToken)
        => Task.FromResult(documentsById.TryGetValue(documentId, out var document) ? document : null);

    public Task<IReadOnlyList<UploadedDocument>> GetByIdsAsync(IEnumerable<string> documentIds, CancellationToken cancellationToken)
    {
        var documents = documentIds.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(id => documentsById.TryGetValue(id, out var document) ? document : null)
            .Where(document => document is not null)
            .Cast<UploadedDocument>()
            .ToArray();

        return Task.FromResult<IReadOnlyList<UploadedDocument>>(documents);
    }

    public Task<IReadOnlyList<UploadedDocument>> ListByOwnerAsync(string ownerPartyId, CancellationToken cancellationToken)
    {
        var documents = documentsById.Values
            .Where(document => string.Equals(document.OwnerPartyId, ownerPartyId, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(document => document.UploadedUtc)
            .ToArray();

        return Task.FromResult<IReadOnlyList<UploadedDocument>>(documents);
    }

    public Task SaveAsync(UploadedDocument document, CancellationToken cancellationToken)
    {
        documentsById[document.Id] = document;
        return Task.CompletedTask;
    }
}

public sealed class InMemoryPartyCommandIdempotencyRepository : IPartyCommandIdempotencyRepository
{
    private readonly ConcurrentDictionary<string, PartyCommandIdempotencyRecord> records = new(StringComparer.OrdinalIgnoreCase);

    public Task<PartyCommandIdempotencyRecord?> GetAsync(string operationName, string idempotencyKey, CancellationToken cancellationToken)
        => Task.FromResult(records.TryGetValue(BuildKey(operationName, idempotencyKey), out var record) ? record : null);

    public Task<bool> TryStartAsync(string operationName, string idempotencyKey, string requestHash, DateTime startedUtc, CancellationToken cancellationToken)
    {
        var key = BuildKey(operationName, idempotencyKey);
        var record = new PartyCommandIdempotencyRecord(operationName, idempotencyKey, requestHash, PartyCommandIdempotencyState.Pending, 0, string.Empty, startedUtc, startedUtc);
        return Task.FromResult(records.TryAdd(key, record));
    }

    public Task CompleteAsync(string operationName, string idempotencyKey, PartyCommandIdempotencyState state, int responseStatusCode, string responsePayload, DateTime completedUtc, CancellationToken cancellationToken)
    {
        var key = BuildKey(operationName, idempotencyKey);
        if (records.TryGetValue(key, out var existing))
        {
            records[key] = existing with { State = state, ResponseStatusCode = responseStatusCode, ResponsePayload = responsePayload, UpdatedUtc = completedUtc };
        }

        return Task.CompletedTask;
    }

    private static string BuildKey(string operationName, string idempotencyKey) => $"{operationName.Trim().ToUpperInvariant()}::{idempotencyKey.Trim().ToUpperInvariant()}";
}
