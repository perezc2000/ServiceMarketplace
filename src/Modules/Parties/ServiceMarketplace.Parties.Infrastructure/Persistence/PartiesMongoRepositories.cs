using System.Collections.Concurrent;
using MongoDB.Driver;
using ServiceMarketplace.Parties.Application.Abstractions;
using ServiceMarketplace.Parties.Domain;
using ServiceMarketplace.SharedKernel.Primitives;

namespace ServiceMarketplace.Parties.Infrastructure.Persistence;

public sealed class MongoUserRepository(PartiesMongoContext mongoContext) : IUserRepository
{
    private IMongoCollection<UserDocument> Collection => mongoContext.Database.GetCollection<UserDocument>(PartiesMongoSchema.Users(mongoContext.Options.CollectionPrefix));

    public async Task<User?> GetByIdAsync(string userId, CancellationToken cancellationToken)
        => MapOrDefault(await Collection.Find(document => document.Id == userId).FirstOrDefaultAsync(cancellationToken));

    public async Task<User?> GetByNormalizedEmailAsync(string normalizedEmail, CancellationToken cancellationToken)
        => MapOrDefault(await Collection.Find(document => document.NormalizedEmail == normalizedEmail.Trim().ToUpperInvariant()).FirstOrDefaultAsync(cancellationToken));

    public async Task<IReadOnlyList<User>> GetByIdsAsync(IEnumerable<string> userIds, CancellationToken cancellationToken)
    {
        var ids = userIds.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (ids.Length == 0)
        {
            return Array.Empty<User>();
        }

        var documents = await Collection.Find(Builders<UserDocument>.Filter.In(document => document.Id, ids)).ToListAsync(cancellationToken);
        return documents.Select(Map).ToArray();
    }

    public Task SaveAsync(User user, CancellationToken cancellationToken)
        => Collection.ReplaceOneAsync(document => document.Id == user.Id, Map(user), new ReplaceOptions { IsUpsert = true }, cancellationToken);

    private static User? MapOrDefault(UserDocument? document) => document is null ? null : Map(document);

    private static User Map(UserDocument document)
    {
        var result = User.Create(document.Id, document.Email, document.DisplayName, EnsureUtc(document.CreatedUtc));
        var user = result.Value!;
        if (!string.Equals(document.DisplayName, user.DisplayName, StringComparison.Ordinal)) { user.Rename(document.DisplayName, EnsureUtc(document.UpdatedUtc)); }
        if (!string.Equals(document.Email, user.Email, StringComparison.Ordinal)) { user.ChangeEmail(document.Email, EnsureUtc(document.UpdatedUtc)); }
        _ = document.Status switch
        {
            UserStatus.Suspended => user.Suspend(document.SuspensionReason ?? "Persistence hydration.", EnsureUtc(document.UpdatedUtc)),
            UserStatus.Archived => user.Archive(EnsureUtc(document.UpdatedUtc)),
            _ => user.Activate(EnsureUtc(document.UpdatedUtc))
        };
        return user;
    }

    private static UserDocument Map(User user) => new() { Id = user.Id, Email = user.Email, NormalizedEmail = user.NormalizedEmail, DisplayName = user.DisplayName, Status = user.Status, SuspensionReason = user.SuspensionReason, CreatedUtc = EnsureUtc(user.CreatedUtc), UpdatedUtc = EnsureUtc(user.UpdatedUtc) };
    private static DateTime EnsureUtc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}

public sealed class MongoCustomerProfileRepository(PartiesMongoContext mongoContext) : ICustomerProfileRepository
{
    private IMongoCollection<CustomerProfileDocument> Collection => mongoContext.Database.GetCollection<CustomerProfileDocument>(PartiesMongoSchema.CustomerProfiles(mongoContext.Options.CollectionPrefix));

    public async Task<CustomerProfile?> GetByIdAsync(string profileId, CancellationToken cancellationToken)
        => await FindAsync(Builders<CustomerProfileDocument>.Filter.Eq(document => document.Id, profileId), cancellationToken);

    public async Task<CustomerProfile?> GetByUserIdAsync(string userId, CancellationToken cancellationToken)
        => await FindAsync(Builders<CustomerProfileDocument>.Filter.Eq(document => document.UserId, userId), cancellationToken);

    public Task SaveAsync(CustomerProfile profile, CancellationToken cancellationToken)
        => Collection.ReplaceOneAsync(document => document.Id == profile.Id, Map(profile), new ReplaceOptions { IsUpsert = true }, cancellationToken);

    private async Task<CustomerProfile?> FindAsync(FilterDefinition<CustomerProfileDocument> filter, CancellationToken cancellationToken)
    {
        var document = await Collection.Find(filter).FirstOrDefaultAsync(cancellationToken);
        if (document is null) { return null; }
        var result = CustomerProfile.Create(document.Id, document.UserId, document.DisplayName, Map(document.ContactPreference), EnsureUtc(document.CreatedUtc));
        var profile = result.Value!;
        _ = profile.UpdateContactPreference(Map(document.ContactPreference), EnsureUtc(document.UpdatedUtc));
        foreach (var address in document.Addresses.Select(Map)) { _ = profile.AddAddress(address, EnsureUtc(document.UpdatedUtc)); }
        return profile;
    }

    private static CustomerProfileDocument Map(CustomerProfile profile) => new() { Id = profile.Id, UserId = profile.UserId, DisplayName = profile.DisplayName, ContactPreference = Map(profile.ContactPreference), Addresses = profile.Addresses.Select(Map).ToList(), CreatedUtc = EnsureUtc(profile.CreatedUtc), UpdatedUtc = EnsureUtc(profile.UpdatedUtc) };
    private static ContactPreferenceDocument Map(ContactPreference preference) => new() { EmailEnabled = preference.EmailEnabled, SmsEnabled = preference.SmsEnabled, PushEnabled = preference.PushEnabled, TimeZoneId = preference.TimeZoneId };
    private static ContactPreference Map(ContactPreferenceDocument preference) => new(preference.EmailEnabled, preference.SmsEnabled, preference.PushEnabled, string.IsNullOrWhiteSpace(preference.TimeZoneId) ? "UTC" : preference.TimeZoneId);
    private static AddressDocument Map(Address address) => new() { Id = address.Id, Line1 = address.Line1, Line2 = address.Line2, City = address.City, Region = address.Region, PostalCode = address.PostalCode, CountryCode = address.CountryCode, AddressType = address.AddressType };
    private static Address Map(AddressDocument address) => new(address.Id, address.Line1, address.Line2, address.City, address.Region, address.PostalCode, address.CountryCode, address.AddressType);
    private static DateTime EnsureUtc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}

public sealed class MongoProviderProfileRepository(PartiesMongoContext mongoContext) : IProviderProfileRepository
{
    private IMongoCollection<ProviderProfileDocument> Collection => mongoContext.Database.GetCollection<ProviderProfileDocument>(PartiesMongoSchema.ProviderProfiles(mongoContext.Options.CollectionPrefix));

    public async Task<ProviderProfile?> GetByIdAsync(string profileId, CancellationToken cancellationToken)
        => await FindAsync(Builders<ProviderProfileDocument>.Filter.Eq(document => document.Id, profileId), cancellationToken);

    public async Task<ProviderProfile?> GetByUserIdAsync(string userId, CancellationToken cancellationToken)
        => await FindAsync(Builders<ProviderProfileDocument>.Filter.Eq(document => document.UserId, userId), cancellationToken);

    public async Task<ProviderProfile?> GetByPublicSlugAsync(string publicSlug, CancellationToken cancellationToken)
        => await FindAsync(Builders<ProviderProfileDocument>.Filter.Eq(document => document.PublicSlug, publicSlug.Trim().ToLowerInvariant()), cancellationToken);

    public async Task<IReadOnlyList<ProviderProfile>> ListVisibleByCoverageZoneAsync(string coverageZoneCode, CancellationToken cancellationToken)
    {
        var builder = Builders<ProviderProfileDocument>.Filter;
        var filter = builder.Eq(document => document.IsPubliclyVisible, true) & builder.Eq("CoverageZones.ZoneCode", coverageZoneCode.Trim().ToUpperInvariant());
        var documents = await Collection.Find(filter).SortBy(document => document.PublicDisplayName).ToListAsync(cancellationToken);
        return documents.Select(Map).ToArray();
    }

    public async Task<IReadOnlyList<ProviderProfile>> ListPendingReviewAsync(CancellationToken cancellationToken)
    {
        var builder = Builders<ProviderProfileDocument>.Filter;
        var filter = builder.Ne(document => document.Verification.SubmittedUtc, null) &
                     builder.In(document => document.Verification.Status, new[] { ProviderVerificationStatus.Pending, ProviderVerificationStatus.UnderReview, ProviderVerificationStatus.Rejected });
        var documents = await Collection.Find(filter).SortBy(document => document.Verification.SubmittedUtc).ToListAsync(cancellationToken);
        return documents.Select(Map).ToArray();
    }

    public Task SaveAsync(ProviderProfile profile, CancellationToken cancellationToken)
        => Collection.ReplaceOneAsync(document => document.Id == profile.Id, Map(profile), new ReplaceOptions { IsUpsert = true }, cancellationToken);

    private async Task<ProviderProfile?> FindAsync(FilterDefinition<ProviderProfileDocument> filter, CancellationToken cancellationToken)
    {
        var document = await Collection.Find(filter).FirstOrDefaultAsync(cancellationToken);
        return document is null ? null : Map(document);
    }

    private static ProviderProfile Map(ProviderProfileDocument document)
        => ProviderProfile.Rehydrate(
            document.Id,
            document.UserId,
            Map(document.BusinessIdentity),
            document.PublicSlug,
            document.PublicDisplayName,
            Map(document.PricingBasis),
            document.OnboardingStatus,
            Map(document.Verification),
            Map(document.AvailabilityProfile),
            document.PayoutReadiness,
            document.ServiceCategoryCodes,
            document.CoverageZones.Select(Map).ToArray(),
            document.PortfolioItems.Select(Map).ToArray(),
            document.IsPubliclyVisible,
            EnsureUtc(document.CreatedUtc),
            EnsureUtc(document.UpdatedUtc));

    private static ProviderProfileDocument Map(ProviderProfile profile) => new()
    {
        Id = profile.Id,
        UserId = profile.UserId,
        BusinessIdentity = Map(profile.BusinessIdentity),
        PublicSlug = profile.PublicSlug,
        PublicDisplayName = profile.PublicDisplayName,
        PricingBasis = Map(profile.PricingBasis),
        OnboardingStatus = profile.OnboardingStatus,
        Verification = Map(profile.Verification),
        AvailabilityProfile = Map(profile.AvailabilityProfile),
        PayoutReadiness = profile.PayoutReadiness,
        IsPubliclyVisible = profile.IsPubliclyVisible,
        ServiceCategoryCodes = profile.ServiceCategoryCodes.ToList(),
        CoverageZones = profile.CoverageZones.Select(Map).ToList(),
        PortfolioItems = profile.PortfolioItems.Select(Map).ToList(),
        CreatedUtc = EnsureUtc(profile.CreatedUtc),
        UpdatedUtc = EnsureUtc(profile.UpdatedUtc)
    };

    private static ProviderBusinessIdentityDocument Map(ProviderBusinessIdentity identity) => new() { LegalBusinessName = identity.LegalBusinessName, TaxResidenceCountryCode = identity.TaxResidenceCountryCode, BusinessType = identity.BusinessType };
    private static ProviderBusinessIdentity Map(ProviderBusinessIdentityDocument identity) => new(identity.LegalBusinessName, identity.TaxResidenceCountryCode, identity.BusinessType);
    private static ProviderPricingBasisDocument Map(ProviderPricingBasis pricingBasis) => new() { PricingModel = pricingBasis.PricingModel, StartingPriceAmount = pricingBasis.StartingPrice?.Amount, StartingPriceCurrency = pricingBasis.StartingPrice?.Currency, UnitLabel = pricingBasis.UnitLabel };
    private static ProviderPricingBasis Map(ProviderPricingBasisDocument pricingBasis) => new(pricingBasis.PricingModel, pricingBasis.StartingPriceAmount.HasValue && !string.IsNullOrWhiteSpace(pricingBasis.StartingPriceCurrency) ? new Money(pricingBasis.StartingPriceAmount.Value, pricingBasis.StartingPriceCurrency) : null, pricingBasis.UnitLabel);
    private static ProviderVerificationDocument Map(ProviderVerification verification) => new() { Status = verification.Status, RequestedUtc = EnsureUtc(verification.RequestedUtc), SubmittedUtc = verification.SubmittedUtc, ReviewStartedUtc = verification.ReviewStartedUtc, ReviewedUtc = verification.ReviewedUtc, ReviewedByUserId = verification.ReviewedByUserId, ReviewNotes = verification.ReviewNotes, DocumentIds = verification.DocumentIds.ToList(), InternalRiskNotes = verification.InternalRiskNotes.ToList() };
    private static ProviderVerification Map(ProviderVerificationDocument verification) => ProviderVerification.Rehydrate(verification.Status, EnsureUtc(verification.RequestedUtc), verification.SubmittedUtc is null ? null : EnsureUtc(verification.SubmittedUtc.Value), verification.ReviewStartedUtc is null ? null : EnsureUtc(verification.ReviewStartedUtc.Value), verification.ReviewedUtc is null ? null : EnsureUtc(verification.ReviewedUtc.Value), verification.ReviewedByUserId, verification.ReviewNotes, verification.DocumentIds, verification.InternalRiskNotes);
    private static AvailabilityProfileDocument Map(AvailabilityProfile availability) => new() { UpdatedUtc = EnsureUtc(availability.UpdatedUtc), WeeklyWindows = availability.WeeklyWindows.Select(Map).ToList(), BlockedPeriods = availability.BlockedPeriods.Select(Map).ToList() };
    private static AvailabilityProfile Map(AvailabilityProfileDocument availability) => new(availability.WeeklyWindows.Select(Map).ToArray(), availability.BlockedPeriods.Select(Map).ToArray(), EnsureUtc(availability.UpdatedUtc));
    private static RecurringAvailabilityWindowDocument Map(RecurringAvailabilityWindow window) => new() { DayOfWeek = window.DayOfWeek, StartsAtLocalTime = window.StartsAtLocalTime, EndsAtLocalTime = window.EndsAtLocalTime };
    private static RecurringAvailabilityWindow Map(RecurringAvailabilityWindowDocument window) => new(window.DayOfWeek, window.StartsAtLocalTime, window.EndsAtLocalTime);
    private static UtcDateTimeRangeDocument Map(UtcDateTimeRange range) => new() { StartsAtUtc = EnsureUtc(range.StartsAtUtc), EndsAtUtc = EnsureUtc(range.EndsAtUtc) };
    private static UtcDateTimeRange Map(UtcDateTimeRangeDocument range) => new(EnsureUtc(range.StartsAtUtc), EnsureUtc(range.EndsAtUtc));
    private static CoverageZoneDocument Map(CoverageZone coverageZone) => new() { ZoneCode = coverageZone.ZoneCode, DisplayName = coverageZone.DisplayName, Center = Map(coverageZone.Center), RadiusKilometers = coverageZone.RadiusKilometers };
    private static CoverageZone Map(CoverageZoneDocument coverageZone) => new(coverageZone.ZoneCode, coverageZone.DisplayName, Map(coverageZone.Center), coverageZone.RadiusKilometers);
    private static GeoPointDocument Map(GeoPoint point) => new() { Latitude = point.Latitude, Longitude = point.Longitude };
    private static GeoPoint Map(GeoPointDocument point) => new(point.Latitude, point.Longitude);
    private static PortfolioItemDocument Map(PortfolioItem item) => new() { Id = item.Id, Title = item.Title, Summary = item.Summary };
    private static PortfolioItem Map(PortfolioItemDocument item) => new(item.Id, item.Title, item.Summary);
    private static DateTime EnsureUtc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}

public sealed class MongoUploadedDocumentRepository(PartiesMongoContext mongoContext) : IUploadedDocumentRepository
{
    private IMongoCollection<UploadedDocumentDocument> Collection => mongoContext.Database.GetCollection<UploadedDocumentDocument>(PartiesMongoSchema.UploadedDocuments(mongoContext.Options.CollectionPrefix));

    public async Task<UploadedDocument?> GetByIdAsync(string documentId, CancellationToken cancellationToken)
    {
        var document = await Collection.Find(item => item.Id == documentId).FirstOrDefaultAsync(cancellationToken);
        return document is null ? null : Map(document);
    }

    public async Task<IReadOnlyList<UploadedDocument>> GetByIdsAsync(IEnumerable<string> documentIds, CancellationToken cancellationToken)
    {
        var ids = documentIds.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (ids.Length == 0)
        {
            return Array.Empty<UploadedDocument>();
        }

        var documents = await Collection.Find(Builders<UploadedDocumentDocument>.Filter.In(document => document.Id, ids)).ToListAsync(cancellationToken);
        return documents.Select(Map).ToArray();
    }

    public async Task<IReadOnlyList<UploadedDocument>> ListByOwnerAsync(string ownerPartyId, CancellationToken cancellationToken)
    {
        var documents = await Collection.Find(item => item.OwnerPartyId == ownerPartyId).SortByDescending(item => item.UploadedUtc).ToListAsync(cancellationToken);
        return documents.Select(Map).ToArray();
    }

    public Task SaveAsync(UploadedDocument document, CancellationToken cancellationToken)
        => Collection.ReplaceOneAsync(item => item.Id == document.Id, Map(document), new ReplaceOptions { IsUpsert = true }, cancellationToken);

    private static UploadedDocument Map(UploadedDocumentDocument document)
        => UploadedDocument.Rehydrate(document.Id, document.OwnerPartyId, document.OwnerType, document.DocumentType, document.FileName, document.ContentType, document.StorageKey, document.ContentLengthBytes, document.VerificationStatus, document.ReviewNotes, document.ReviewedByUserId, EnsureUtc(document.UploadedUtc), EnsureUtc(document.UpdatedUtc), document.ReviewedUtc is null ? null : EnsureUtc(document.ReviewedUtc.Value));

    private static UploadedDocumentDocument Map(UploadedDocument document) => new()
    {
        Id = document.Id,
        OwnerPartyId = document.OwnerPartyId,
        OwnerType = document.OwnerType,
        DocumentType = document.DocumentType,
        FileName = document.FileName,
        ContentType = document.ContentType,
        StorageKey = document.StorageKey,
        ContentLengthBytes = document.ContentLengthBytes,
        VerificationStatus = document.VerificationStatus,
        ReviewNotes = document.ReviewNotes,
        ReviewedByUserId = document.ReviewedByUserId,
        UploadedUtc = EnsureUtc(document.UploadedUtc),
        UpdatedUtc = EnsureUtc(document.UpdatedUtc),
        ReviewedUtc = document.ReviewedUtc
    };

    private static DateTime EnsureUtc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}

public sealed class MongoPartyCommandIdempotencyRepository(PartiesMongoContext mongoContext) : IPartyCommandIdempotencyRepository
{
    private IMongoCollection<PartyCommandIdempotencyDocument> Collection => mongoContext.Database.GetCollection<PartyCommandIdempotencyDocument>(PartiesMongoSchema.CommandIdempotency(mongoContext.Options.CollectionPrefix));

    public async Task<PartyCommandIdempotencyRecord?> GetAsync(string operationName, string idempotencyKey, CancellationToken cancellationToken)
    {
        var document = await Collection.Find(Builders<PartyCommandIdempotencyDocument>.Filter.Eq(item => item.OperationName, operationName) & Builders<PartyCommandIdempotencyDocument>.Filter.Eq(item => item.IdempotencyKey, idempotencyKey)).FirstOrDefaultAsync(cancellationToken);
        return document is null ? null : Map(document);
    }

    public async Task<bool> TryStartAsync(string operationName, string idempotencyKey, string requestHash, DateTime startedUtc, CancellationToken cancellationToken)
    {
        try
        {
            await Collection.InsertOneAsync(new PartyCommandIdempotencyDocument { Id = $"{operationName}:{idempotencyKey}", OperationName = operationName, IdempotencyKey = idempotencyKey, RequestHash = requestHash, State = PartyCommandIdempotencyState.Pending, ResponseStatusCode = 0, ResponsePayload = string.Empty, CreatedUtc = startedUtc, UpdatedUtc = startedUtc }, cancellationToken: cancellationToken);
            return true;
        }
        catch (MongoWriteException exception) when (exception.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            return false;
        }
    }

    public async Task CompleteAsync(string operationName, string idempotencyKey, PartyCommandIdempotencyState state, int responseStatusCode, string responsePayload, DateTime completedUtc, CancellationToken cancellationToken)
    {
        var document = await Collection.Find(item => item.OperationName == operationName && item.IdempotencyKey == idempotencyKey).FirstOrDefaultAsync(cancellationToken);
        if (document is null) { return; }
        document.State = state;
        document.ResponseStatusCode = responseStatusCode;
        document.ResponsePayload = responsePayload;
        document.UpdatedUtc = completedUtc;
        await Collection.ReplaceOneAsync(item => item.Id == document.Id, document, new ReplaceOptions { IsUpsert = false }, cancellationToken);
    }

    private static PartyCommandIdempotencyRecord Map(PartyCommandIdempotencyDocument document)
        => new(document.OperationName, document.IdempotencyKey, document.RequestHash, document.State, document.ResponseStatusCode, document.ResponsePayload, EnsureUtc(document.CreatedUtc), EnsureUtc(document.UpdatedUtc));

    private static DateTime EnsureUtc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}
