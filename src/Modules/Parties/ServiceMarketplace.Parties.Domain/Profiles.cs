using ServiceMarketplace.SharedKernel.Primitives;
using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.Parties.Domain;

public sealed class CustomerProfile
{
    private readonly List<Address> addresses = [];

    private CustomerProfile(string id, string userId, string displayName, ContactPreference contactPreference, IEnumerable<Address> addresses, DateTime createdUtc, DateTime updatedUtc)
    {
        Id = id;
        UserId = userId;
        DisplayName = displayName;
        ContactPreference = contactPreference;
        this.addresses.AddRange(addresses);
        CreatedUtc = createdUtc;
        UpdatedUtc = updatedUtc;
    }

    public string Id { get; }
    public string UserId { get; }
    public string DisplayName { get; private set; }
    public ContactPreference ContactPreference { get; private set; }
    public IReadOnlyCollection<Address> Addresses => addresses;
    public DateTime CreatedUtc { get; }
    public DateTime UpdatedUtc { get; private set; }

    public static Result<CustomerProfile> Create(string id, string userId, string displayName, ContactPreference contactPreference, DateTime createdUtc)
    {
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(displayName))
        {
            return Result<CustomerProfile>.Failure(new Error("parties.customer_profile.required", "Customer profile id, user id, and display name are required."));
        }

        if (createdUtc.Kind != DateTimeKind.Utc)
        {
            return Result<CustomerProfile>.Failure(new Error("parties.customer_profile.created_utc_required", "Customer profile timestamps must be in UTC."));
        }

        return Result<CustomerProfile>.Success(new CustomerProfile(id.Trim(), userId.Trim(), displayName.Trim(), contactPreference, Array.Empty<Address>(), createdUtc, createdUtc));
    }

    public Result Rename(string displayName, DateTime updatedUtc)
    {
        if (string.IsNullOrWhiteSpace(displayName))
        {
            return Result.Failure(new Error("parties.customer_profile.display_name_required", "Customer display name is required."));
        }

        if (updatedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("parties.customer_profile.updated_utc_required", "Customer profile updates must use UTC."));
        }

        DisplayName = displayName.Trim();
        UpdatedUtc = updatedUtc;
        return Result.Success();
    }

    public Result AddAddress(Address address, DateTime updatedUtc)
    {
        if (updatedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("parties.customer_profile.address_utc_required", "Address changes must use UTC."));
        }

        addresses.RemoveAll(existing => existing.Id.Equals(address.Id, StringComparison.OrdinalIgnoreCase));
        addresses.Add(address);
        UpdatedUtc = updatedUtc;
        return Result.Success();
    }

    public Result ReplaceAddresses(IEnumerable<Address> updatedAddresses, DateTime updatedUtc)
    {
        if (updatedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("parties.customer_profile.address_utc_required", "Address changes must use UTC."));
        }

        addresses.Clear();
        addresses.AddRange(updatedAddresses);
        UpdatedUtc = updatedUtc;
        return Result.Success();
    }

    public Result UpdateContactPreference(ContactPreference preference, DateTime updatedUtc)
    {
        if (updatedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("parties.customer_profile.contact_utc_required", "Contact preference changes must use UTC."));
        }

        ContactPreference = preference;
        UpdatedUtc = updatedUtc;
        return Result.Success();
    }
}

public sealed class ProviderProfile
{
    private readonly List<CoverageZone> coverageZones = [];
    private readonly List<PortfolioItem> portfolioItems = [];

    private ProviderProfile(string id, string userId, ProviderBusinessIdentity businessIdentity, string publicSlug, string publicDisplayName, ProviderVerification verification, AvailabilityProfile availabilityProfile, PayoutReadinessStatus payoutReadiness, IEnumerable<CoverageZone> coverageZones, IEnumerable<PortfolioItem> portfolioItems, DateTime createdUtc, DateTime updatedUtc)
    {
        Id = id;
        UserId = userId;
        BusinessIdentity = businessIdentity;
        PublicSlug = publicSlug;
        PublicDisplayName = publicDisplayName;
        Verification = verification;
        AvailabilityProfile = availabilityProfile;
        PayoutReadiness = payoutReadiness;
        this.coverageZones.AddRange(coverageZones);
        this.portfolioItems.AddRange(portfolioItems);
        CreatedUtc = createdUtc;
        UpdatedUtc = updatedUtc;
    }

    public string Id { get; }
    public string UserId { get; }
    public ProviderBusinessIdentity BusinessIdentity { get; private set; }
    public string PublicSlug { get; private set; }
    public string PublicDisplayName { get; private set; }
    public ProviderVerification Verification { get; private set; }
    public AvailabilityProfile AvailabilityProfile { get; private set; }
    public PayoutReadinessStatus PayoutReadiness { get; private set; }
    public bool IsPubliclyVisible { get; private set; }
    public IReadOnlyCollection<CoverageZone> CoverageZones => coverageZones;
    public IReadOnlyCollection<PortfolioItem> PortfolioItems => portfolioItems;
    public DateTime CreatedUtc { get; }
    public DateTime UpdatedUtc { get; private set; }

    public static Result<ProviderProfile> Create(string id, string userId, ProviderBusinessIdentity businessIdentity, string publicSlug, string publicDisplayName, DateTime createdUtc)
    {
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(publicSlug) || string.IsNullOrWhiteSpace(publicDisplayName))
        {
            return Result<ProviderProfile>.Failure(new Error("parties.provider_profile.required", "Provider profile id, user id, slug, and display name are required."));
        }

        if (createdUtc.Kind != DateTimeKind.Utc)
        {
            return Result<ProviderProfile>.Failure(new Error("parties.provider_profile.created_utc_required", "Provider profile timestamps must be in UTC."));
        }

        return Result<ProviderProfile>.Success(new ProviderProfile(id.Trim(), userId.Trim(), businessIdentity, publicSlug.Trim().ToLowerInvariant(), publicDisplayName.Trim(), ProviderVerification.Pending(createdUtc), AvailabilityProfile.Empty(createdUtc), PayoutReadinessStatus.NotReady, Array.Empty<CoverageZone>(), Array.Empty<PortfolioItem>(), createdUtc, createdUtc));
    }

    public Result UpdatePublicListing(string publicSlug, string publicDisplayName, DateTime updatedUtc)
    {
        if (string.IsNullOrWhiteSpace(publicSlug) || string.IsNullOrWhiteSpace(publicDisplayName))
        {
            return Result.Failure(new Error("parties.provider_profile.public_listing_required", "Provider public slug and display name are required."));
        }

        if (updatedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("parties.provider_profile.updated_utc_required", "Provider profile updates must use UTC."));
        }

        PublicSlug = publicSlug.Trim().ToLowerInvariant();
        PublicDisplayName = publicDisplayName.Trim();
        UpdatedUtc = updatedUtc;
        return Result.Success();
    }

    public Result AddCoverageZone(CoverageZone coverageZone, DateTime updatedUtc)
    {
        if (updatedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("parties.provider_profile.coverage_utc_required", "Coverage changes must use UTC."));
        }

        coverageZones.RemoveAll(existing => existing.ZoneCode.Equals(coverageZone.ZoneCode, StringComparison.OrdinalIgnoreCase));
        coverageZones.Add(coverageZone);
        UpdatedUtc = updatedUtc;
        return Result.Success();
    }

    public Result ReplaceCoverageZones(IEnumerable<CoverageZone> updatedCoverageZones, DateTime updatedUtc)
    {
        if (updatedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("parties.provider_profile.coverage_utc_required", "Coverage changes must use UTC."));
        }

        coverageZones.Clear();
        coverageZones.AddRange(updatedCoverageZones);
        UpdatedUtc = updatedUtc;
        return Result.Success();
    }

    public Result ReplaceAvailability(AvailabilityProfile availabilityProfile, DateTime updatedUtc)
    {
        if (updatedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("parties.provider_profile.availability_utc_required", "Availability changes must use UTC."));
        }

        AvailabilityProfile = availabilityProfile;
        UpdatedUtc = updatedUtc;
        return Result.Success();
    }

    public Result AddPortfolioItem(PortfolioItem item, DateTime updatedUtc)
    {
        if (updatedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("parties.provider_profile.portfolio_utc_required", "Portfolio changes must use UTC."));
        }

        portfolioItems.RemoveAll(existing => existing.Id.Equals(item.Id, StringComparison.OrdinalIgnoreCase));
        portfolioItems.Add(item);
        UpdatedUtc = updatedUtc;
        return Result.Success();
    }

    public Result ReplacePortfolioItems(IEnumerable<PortfolioItem> updatedPortfolioItems, DateTime updatedUtc)
    {
        if (updatedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("parties.provider_profile.portfolio_utc_required", "Portfolio changes must use UTC."));
        }

        portfolioItems.Clear();
        portfolioItems.AddRange(updatedPortfolioItems);
        UpdatedUtc = updatedUtc;
        return Result.Success();
    }

    public Result SetVerification(ProviderVerification verification, DateTime updatedUtc)
    {
        if (updatedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("parties.provider_profile.verification_utc_required", "Verification changes must use UTC."));
        }

        Verification = verification;
        UpdatedUtc = updatedUtc;
        return Result.Success();
    }

    public Result SetPayoutReadiness(PayoutReadinessStatus payoutReadiness, DateTime updatedUtc)
    {
        if (updatedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("parties.provider_profile.payout_utc_required", "Payout readiness changes must use UTC."));
        }

        PayoutReadiness = payoutReadiness;
        UpdatedUtc = updatedUtc;
        return Result.Success();
    }

    public Result Publish(DateTime publishedUtc)
    {
        if (publishedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("parties.provider_profile.publish_utc_required", "Profile publication must use UTC."));
        }

        if (Verification.Status != ProviderVerificationStatus.Verified)
        {
            return Result.Failure(new Error("parties.provider_profile.verification_required", "Providers must be verified before being publicly visible."));
        }

        if (PayoutReadiness != PayoutReadinessStatus.Ready)
        {
            return Result.Failure(new Error("parties.provider_profile.payout_required", "Providers must be payout ready before being publicly visible."));
        }

        if (coverageZones.Count == 0)
        {
            return Result.Failure(new Error("parties.provider_profile.coverage_required", "At least one coverage zone is required before publishing."));
        }

        IsPubliclyVisible = true;
        UpdatedUtc = publishedUtc;
        return Result.Success();
    }
}

public sealed class UploadedDocument
{
    private UploadedDocument(string id, string ownerPartyId, string ownerType, string documentType, string fileName, string contentType, string storageKey, DocumentVerificationStatus verificationStatus, DateTime uploadedUtc, DateTime updatedUtc, DateTime? verifiedUtc)
    {
        Id = id;
        OwnerPartyId = ownerPartyId;
        OwnerType = ownerType;
        DocumentType = documentType;
        FileName = fileName;
        ContentType = contentType;
        StorageKey = storageKey;
        VerificationStatus = verificationStatus;
        UploadedUtc = uploadedUtc;
        UpdatedUtc = updatedUtc;
        VerifiedUtc = verifiedUtc;
    }

    public string Id { get; }
    public string OwnerPartyId { get; }
    public string OwnerType { get; }
    public string DocumentType { get; }
    public string FileName { get; }
    public string ContentType { get; }
    public string StorageKey { get; }
    public DocumentVerificationStatus VerificationStatus { get; private set; }
    public DateTime UploadedUtc { get; }
    public DateTime UpdatedUtc { get; private set; }
    public DateTime? VerifiedUtc { get; private set; }

    public static Result<UploadedDocument> Create(string id, string ownerPartyId, string ownerType, string documentType, string fileName, string contentType, string storageKey, DateTime uploadedUtc)
    {
        if (new[] { id, ownerPartyId, ownerType, documentType, fileName, contentType, storageKey }.Any(string.IsNullOrWhiteSpace))
        {
            return Result<UploadedDocument>.Failure(new Error("parties.uploaded_document.required", "Document metadata is incomplete."));
        }

        if (uploadedUtc.Kind != DateTimeKind.Utc)
        {
            return Result<UploadedDocument>.Failure(new Error("parties.uploaded_document.uploaded_utc_required", "Document timestamps must use UTC."));
        }

        return Result<UploadedDocument>.Success(new UploadedDocument(id.Trim(), ownerPartyId.Trim(), ownerType.Trim(), documentType.Trim(), fileName.Trim(), contentType.Trim(), storageKey.Trim(), DocumentVerificationStatus.Pending, uploadedUtc, uploadedUtc, null));
    }

    public Result MarkVerified(DateTime verifiedUtc)
    {
        if (verifiedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("parties.uploaded_document.verified_utc_required", "Document verification must use UTC."));
        }

        VerificationStatus = DocumentVerificationStatus.Verified;
        VerifiedUtc = verifiedUtc;
        UpdatedUtc = verifiedUtc;
        return Result.Success();
    }

    public Result MarkRejected(DateTime reviewedUtc)
    {
        if (reviewedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("parties.uploaded_document.rejected_utc_required", "Document review must use UTC."));
        }

        VerificationStatus = DocumentVerificationStatus.Rejected;
        UpdatedUtc = reviewedUtc;
        return Result.Success();
    }
}

public sealed record ProviderBusinessIdentity
{
    public ProviderBusinessIdentity(string legalBusinessName, string taxResidenceCountryCode, string businessType)
    {
        LegalBusinessName = string.IsNullOrWhiteSpace(legalBusinessName) ? throw new ArgumentException("Legal business name is required.", nameof(legalBusinessName)) : legalBusinessName.Trim();
        TaxResidenceCountryCode = string.IsNullOrWhiteSpace(taxResidenceCountryCode) ? throw new ArgumentException("Tax residence country code is required.", nameof(taxResidenceCountryCode)) : taxResidenceCountryCode.Trim().ToUpperInvariant();
        BusinessType = string.IsNullOrWhiteSpace(businessType) ? throw new ArgumentException("Business type is required.", nameof(businessType)) : businessType.Trim();
    }

    public string LegalBusinessName { get; }
    public string TaxResidenceCountryCode { get; }
    public string BusinessType { get; }
}

public sealed record ContactPreference(bool EmailEnabled, bool SmsEnabled, bool PushEnabled, string TimeZoneId)
{
    public static ContactPreference Default() => new(true, false, true, "UTC");
}

public sealed record Address
{
    public Address(string id, string line1, string? line2, string city, string region, string postalCode, string countryCode, AddressType addressType)
    {
        Id = string.IsNullOrWhiteSpace(id) ? throw new ArgumentException("Address id is required.", nameof(id)) : id.Trim();
        Line1 = string.IsNullOrWhiteSpace(line1) ? throw new ArgumentException("Address line 1 is required.", nameof(line1)) : line1.Trim();
        Line2 = string.IsNullOrWhiteSpace(line2) ? null : line2.Trim();
        City = string.IsNullOrWhiteSpace(city) ? throw new ArgumentException("City is required.", nameof(city)) : city.Trim();
        Region = string.IsNullOrWhiteSpace(region) ? throw new ArgumentException("Region is required.", nameof(region)) : region.Trim();
        PostalCode = string.IsNullOrWhiteSpace(postalCode) ? throw new ArgumentException("Postal code is required.", nameof(postalCode)) : postalCode.Trim();
        CountryCode = string.IsNullOrWhiteSpace(countryCode) ? throw new ArgumentException("Country code is required.", nameof(countryCode)) : countryCode.Trim().ToUpperInvariant();
        AddressType = addressType;
    }

    public string Id { get; }
    public string Line1 { get; }
    public string? Line2 { get; }
    public string City { get; }
    public string Region { get; }
    public string PostalCode { get; }
    public string CountryCode { get; }
    public AddressType AddressType { get; }
}

public sealed record CoverageZone
{
    public CoverageZone(string zoneCode, string displayName, GeoPoint center, int radiusKilometers)
    {
        ZoneCode = string.IsNullOrWhiteSpace(zoneCode) ? throw new ArgumentException("Zone code is required.", nameof(zoneCode)) : zoneCode.Trim().ToUpperInvariant();
        DisplayName = string.IsNullOrWhiteSpace(displayName) ? throw new ArgumentException("Zone display name is required.", nameof(displayName)) : displayName.Trim();
        Center = center;
        RadiusKilometers = radiusKilometers <= 0 ? throw new ArgumentOutOfRangeException(nameof(radiusKilometers), "Coverage radius must be greater than zero.") : radiusKilometers;
    }

    public string ZoneCode { get; }
    public string DisplayName { get; }
    public GeoPoint Center { get; }
    public int RadiusKilometers { get; }
}

public sealed record GeoPoint
{
    public GeoPoint(decimal latitude, decimal longitude)
    {
        Latitude = latitude is < -90 or > 90 ? throw new ArgumentOutOfRangeException(nameof(latitude), "Latitude must be within [-90, 90].") : latitude;
        Longitude = longitude is < -180 or > 180 ? throw new ArgumentOutOfRangeException(nameof(longitude), "Longitude must be within [-180, 180].") : longitude;
    }

    public decimal Latitude { get; }
    public decimal Longitude { get; }
}

public sealed record ProviderVerification
{
    public ProviderVerification(ProviderVerificationStatus status, DateTime requestedUtc, DateTime? reviewedUtc, string? reviewNotes, IReadOnlyCollection<string> documentIds)
    {
        if (requestedUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Verification timestamps must use UTC.", nameof(requestedUtc));
        }

        Status = status;
        RequestedUtc = requestedUtc;
        ReviewedUtc = reviewedUtc?.Kind == DateTimeKind.Utc ? reviewedUtc : reviewedUtc is null ? null : DateTime.SpecifyKind(reviewedUtc.Value, DateTimeKind.Utc);
        ReviewNotes = string.IsNullOrWhiteSpace(reviewNotes) ? null : reviewNotes.Trim();
        DocumentIds = documentIds;
    }

    public ProviderVerificationStatus Status { get; }
    public DateTime RequestedUtc { get; }
    public DateTime? ReviewedUtc { get; }
    public string? ReviewNotes { get; }
    public IReadOnlyCollection<string> DocumentIds { get; }

    public static ProviderVerification Pending(DateTime requestedUtc) => new(ProviderVerificationStatus.Pending, requestedUtc, null, null, Array.Empty<string>());
}

public sealed record AvailabilityProfile
{
    public AvailabilityProfile(IReadOnlyCollection<RecurringAvailabilityWindow> weeklyWindows, IReadOnlyCollection<UtcDateTimeRange> blockedPeriods, DateTime updatedUtc)
    {
        if (updatedUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Availability timestamps must use UTC.", nameof(updatedUtc));
        }

        WeeklyWindows = weeklyWindows;
        BlockedPeriods = blockedPeriods;
        UpdatedUtc = updatedUtc;
    }

    public IReadOnlyCollection<RecurringAvailabilityWindow> WeeklyWindows { get; }
    public IReadOnlyCollection<UtcDateTimeRange> BlockedPeriods { get; }
    public DateTime UpdatedUtc { get; }

    public static AvailabilityProfile Empty(DateTime updatedUtc) => new(Array.Empty<RecurringAvailabilityWindow>(), Array.Empty<UtcDateTimeRange>(), updatedUtc);
}

public sealed record RecurringAvailabilityWindow
{
    public RecurringAvailabilityWindow(DayOfWeek dayOfWeek, TimeOnly startsAtLocalTime, TimeOnly endsAtLocalTime)
    {
        if (endsAtLocalTime <= startsAtLocalTime)
        {
            throw new ArgumentOutOfRangeException(nameof(endsAtLocalTime), "Availability windows must end after they start.");
        }

        DayOfWeek = dayOfWeek;
        StartsAtLocalTime = startsAtLocalTime;
        EndsAtLocalTime = endsAtLocalTime;
    }

    public DayOfWeek DayOfWeek { get; }
    public TimeOnly StartsAtLocalTime { get; }
    public TimeOnly EndsAtLocalTime { get; }
}

public sealed record PortfolioItem
{
    public PortfolioItem(string id, string title, string summary)
    {
        Id = string.IsNullOrWhiteSpace(id) ? throw new ArgumentException("Portfolio item id is required.", nameof(id)) : id.Trim();
        Title = string.IsNullOrWhiteSpace(title) ? throw new ArgumentException("Portfolio item title is required.", nameof(title)) : title.Trim();
        Summary = string.IsNullOrWhiteSpace(summary) ? throw new ArgumentException("Portfolio item summary is required.", nameof(summary)) : summary.Trim();
    }

    public string Id { get; }
    public string Title { get; }
    public string Summary { get; }
}

public enum AddressType
{
    Billing = 1,
    ServiceLocation = 2,
    Mailing = 3
}

public enum ProviderVerificationStatus
{
    Pending = 1,
    InReview = 2,
    Verified = 3,
    Rejected = 4,
    Expired = 5
}

public enum PayoutReadinessStatus
{
    NotReady = 1,
    PendingRequirements = 2,
    Ready = 3,
    Restricted = 4
}

public enum DocumentVerificationStatus
{
    Pending = 1,
    Verified = 2,
    Rejected = 3
}
