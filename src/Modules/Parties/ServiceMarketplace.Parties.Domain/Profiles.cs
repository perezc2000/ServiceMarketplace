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
    private readonly List<string> serviceCategoryCodes = [];
    private readonly List<CoverageZone> coverageZones = [];
    private readonly List<PortfolioItem> portfolioItems = [];

    private ProviderProfile(
        string id,
        string userId,
        ProviderBusinessIdentity businessIdentity,
        string publicSlug,
        string publicDisplayName,
        ProviderPricingBasis pricingBasis,
        ProviderOnboardingStatus onboardingStatus,
        ProviderVerification verification,
        AvailabilityProfile availabilityProfile,
        PayoutReadinessStatus payoutReadiness,
        IEnumerable<string> serviceCategoryCodes,
        IEnumerable<CoverageZone> coverageZones,
        IEnumerable<PortfolioItem> portfolioItems,
        bool isPubliclyVisible,
        DateTime createdUtc,
        DateTime updatedUtc)
    {
        Id = id;
        UserId = userId;
        BusinessIdentity = businessIdentity;
        PublicSlug = publicSlug;
        PublicDisplayName = publicDisplayName;
        PricingBasis = pricingBasis;
        OnboardingStatus = onboardingStatus;
        Verification = verification;
        AvailabilityProfile = availabilityProfile;
        PayoutReadiness = payoutReadiness;
        this.serviceCategoryCodes.AddRange(serviceCategoryCodes);
        this.coverageZones.AddRange(coverageZones);
        this.portfolioItems.AddRange(portfolioItems);
        IsPubliclyVisible = isPubliclyVisible;
        CreatedUtc = createdUtc;
        UpdatedUtc = updatedUtc;
    }

    public string Id { get; }
    public string UserId { get; }
    public ProviderBusinessIdentity BusinessIdentity { get; private set; }
    public string PublicSlug { get; private set; }
    public string PublicDisplayName { get; private set; }
    public ProviderPricingBasis PricingBasis { get; private set; }
    public ProviderOnboardingStatus OnboardingStatus { get; private set; }
    public ProviderVerification Verification { get; private set; }
    public AvailabilityProfile AvailabilityProfile { get; private set; }
    public PayoutReadinessStatus PayoutReadiness { get; private set; }
    public bool IsPubliclyVisible { get; private set; }
    public IReadOnlyCollection<string> ServiceCategoryCodes => serviceCategoryCodes;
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

        return Result<ProviderProfile>.Success(new ProviderProfile(
            id.Trim(),
            userId.Trim(),
            businessIdentity,
            NormalizeSlug(publicSlug),
            publicDisplayName.Trim(),
            ProviderPricingBasis.Unspecified(),
            ProviderOnboardingStatus.Draft,
            ProviderVerification.Pending(createdUtc),
            AvailabilityProfile.Empty(createdUtc),
            PayoutReadinessStatus.NotReady,
            Array.Empty<string>(),
            Array.Empty<CoverageZone>(),
            Array.Empty<PortfolioItem>(),
            false,
            createdUtc,
            createdUtc));
    }

    public static ProviderProfile Rehydrate(
        string id,
        string userId,
        ProviderBusinessIdentity businessIdentity,
        string publicSlug,
        string publicDisplayName,
        ProviderPricingBasis pricingBasis,
        ProviderOnboardingStatus onboardingStatus,
        ProviderVerification verification,
        AvailabilityProfile availabilityProfile,
        PayoutReadinessStatus payoutReadiness,
        IEnumerable<string> serviceCategoryCodes,
        IEnumerable<CoverageZone> coverageZones,
        IEnumerable<PortfolioItem> portfolioItems,
        bool isPubliclyVisible,
        DateTime createdUtc,
        DateTime updatedUtc)
        => new(
            id,
            userId,
            businessIdentity,
            NormalizeSlug(publicSlug),
            publicDisplayName.Trim(),
            pricingBasis,
            onboardingStatus,
            verification,
            availabilityProfile,
            payoutReadiness,
            NormalizeCategories(serviceCategoryCodes),
            coverageZones,
            portfolioItems,
            isPubliclyVisible,
            EnsureUtc(createdUtc, nameof(createdUtc)),
            EnsureUtc(updatedUtc, nameof(updatedUtc)));

    public Result UpdateOnboarding(
        ProviderBusinessIdentity businessIdentity,
        string publicSlug,
        string publicDisplayName,
        IEnumerable<string> categoryCodes,
        ProviderPricingBasis pricingBasis,
        IEnumerable<CoverageZone> updatedCoverageZones,
        AvailabilityProfile availabilityProfile,
        IEnumerable<PortfolioItem> updatedPortfolioItems,
        PayoutReadinessStatus payoutReadiness,
        DateTime updatedUtc)
    {
        if (updatedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("parties.provider_profile.updated_utc_required", "Provider profile updates must use UTC."));
        }

        if (OnboardingStatus == ProviderOnboardingStatus.Suspended)
        {
            return Result.Failure(new Error("parties.provider_profile.suspended", "Suspended providers cannot update onboarding until an administrator reopens the record."));
        }

        var normalizedSlug = NormalizeSlug(publicSlug);
        var normalizedCategories = NormalizeCategories(categoryCodes);

        if (string.IsNullOrWhiteSpace(normalizedSlug) || string.IsNullOrWhiteSpace(publicDisplayName))
        {
            return Result.Failure(new Error("parties.provider_profile.public_listing_required", "Provider public slug and display name are required."));
        }

        BusinessIdentity = businessIdentity;
        PublicSlug = normalizedSlug;
        PublicDisplayName = publicDisplayName.Trim();
        PricingBasis = pricingBasis;
        AvailabilityProfile = availabilityProfile;
        PayoutReadiness = payoutReadiness;
        serviceCategoryCodes.Clear();
        serviceCategoryCodes.AddRange(normalizedCategories);
        coverageZones.Clear();
        coverageZones.AddRange(updatedCoverageZones);
        portfolioItems.Clear();
        portfolioItems.AddRange(updatedPortfolioItems);
        UpdatedUtc = updatedUtc;

        if (OnboardingStatus == ProviderOnboardingStatus.Draft)
        {
            OnboardingStatus = ProviderOnboardingStatus.InProgress;
        }

        if (Verification.Status == ProviderVerificationStatus.Approved)
        {
            Verification = Verification.ReopenForChanges(updatedUtc, "Provider onboarding details changed after approval.");
            OnboardingStatus = ProviderOnboardingStatus.ActionRequired;
            IsPubliclyVisible = false;
        }

        return Result.Success();
    }

    public Result AttachDocument(string documentId, DateTime updatedUtc)
    {
        if (string.IsNullOrWhiteSpace(documentId))
        {
            return Result.Failure(new Error("parties.provider_profile.document_id_required", "A document id is required."));
        }

        if (updatedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("parties.provider_profile.document_utc_required", "Document changes must use UTC."));
        }

        var result = Verification.AttachDocument(documentId, updatedUtc);
        if (result.IsFailure)
        {
            return result;
        }

        if (OnboardingStatus == ProviderOnboardingStatus.Draft)
        {
            OnboardingStatus = ProviderOnboardingStatus.InProgress;
        }

        if (Verification.Status == ProviderVerificationStatus.Pending && IsPubliclyVisible)
        {
            OnboardingStatus = ProviderOnboardingStatus.ActionRequired;
            IsPubliclyVisible = false;
        }

        UpdatedUtc = updatedUtc;
        return Result.Success();
    }

    public Result SubmitForReview(DateTime submittedUtc)
    {
        if (submittedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("parties.provider_profile.submit_utc_required", "Provider review submission must use UTC."));
        }

        var readiness = EnsureReadyForReview();
        if (readiness.IsFailure)
        {
            return readiness;
        }

        var submitResult = Verification.SubmitForReview(submittedUtc);
        if (submitResult.IsFailure)
        {
            return submitResult;
        }

        OnboardingStatus = ProviderOnboardingStatus.Submitted;
        IsPubliclyVisible = false;
        UpdatedUtc = submittedUtc;
        return Result.Success();
    }

    public Result StartReview(string reviewerUserId, string? reviewNote, string? internalRiskNote, DateTime reviewedUtc)
    {
        var result = Verification.StartReview(reviewerUserId, reviewNote, internalRiskNote, reviewedUtc);
        if (result.IsFailure)
        {
            return result;
        }

        OnboardingStatus = ProviderOnboardingStatus.UnderReview;
        UpdatedUtc = reviewedUtc;
        return Result.Success();
    }

    public Result Approve(string reviewerUserId, string? reviewNote, string? internalRiskNote, DateTime approvedUtc)
    {
        var result = Verification.Approve(reviewerUserId, reviewNote, internalRiskNote, approvedUtc);
        if (result.IsFailure)
        {
            return result;
        }

        OnboardingStatus = ProviderOnboardingStatus.Approved;
        UpdatedUtc = approvedUtc;
        TryPublishIfEligible(approvedUtc);
        return Result.Success();
    }

    public Result Reject(string reviewerUserId, string reviewNote, string? internalRiskNote, DateTime rejectedUtc)
    {
        var result = Verification.Reject(reviewerUserId, reviewNote, internalRiskNote, rejectedUtc);
        if (result.IsFailure)
        {
            return result;
        }

        OnboardingStatus = ProviderOnboardingStatus.ActionRequired;
        IsPubliclyVisible = false;
        UpdatedUtc = rejectedUtc;
        return Result.Success();
    }

    public Result Suspend(string reviewerUserId, string reviewNote, string? internalRiskNote, DateTime suspendedUtc)
    {
        var result = Verification.Suspend(reviewerUserId, reviewNote, internalRiskNote, suspendedUtc);
        if (result.IsFailure)
        {
            return result;
        }

        OnboardingStatus = ProviderOnboardingStatus.Suspended;
        IsPubliclyVisible = false;
        UpdatedUtc = suspendedUtc;
        return Result.Success();
    }

    public Result AddInternalRiskNote(string note, DateTime updatedUtc)
    {
        var result = Verification.AddInternalRiskNote(note, updatedUtc);
        if (result.IsFailure)
        {
            return result;
        }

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
        if (payoutReadiness != PayoutReadinessStatus.Ready)
        {
            IsPubliclyVisible = false;
        }
        else
        {
            TryPublishIfEligible(updatedUtc);
        }

        UpdatedUtc = updatedUtc;
        return Result.Success();
    }

    public Result Publish(DateTime publishedUtc)
    {
        if (publishedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("parties.provider_profile.publish_utc_required", "Profile publication must use UTC."));
        }

        var publishResult = EnsureReadyForPublication();
        if (publishResult.IsFailure)
        {
            return publishResult;
        }

        IsPubliclyVisible = true;
        UpdatedUtc = publishedUtc;
        return Result.Success();
    }

    private Result EnsureReadyForReview()
    {
        if (string.IsNullOrWhiteSpace(PublicSlug) || string.IsNullOrWhiteSpace(PublicDisplayName))
        {
            return Result.Failure(new Error("parties.provider_profile.public_listing_required", "Provider public slug and display name are required before review."));
        }

        if (serviceCategoryCodes.Count == 0)
        {
            return Result.Failure(new Error("parties.provider_profile.categories_required", "At least one service category is required before review."));
        }

        if (PricingBasis.IsUnspecified)
        {
            return Result.Failure(new Error("parties.provider_profile.pricing_required", "A pricing basis is required before review."));
        }

        if (coverageZones.Count == 0)
        {
            return Result.Failure(new Error("parties.provider_profile.coverage_required", "At least one coverage zone is required before review."));
        }

        if (AvailabilityProfile.WeeklyWindows.Count == 0)
        {
            return Result.Failure(new Error("parties.provider_profile.availability_required", "Availability windows are required before review."));
        }

        if (portfolioItems.Count == 0)
        {
            return Result.Failure(new Error("parties.provider_profile.portfolio_required", "At least one portfolio item is required before review."));
        }

        if (Verification.DocumentIds.Count == 0)
        {
            return Result.Failure(new Error("parties.provider_profile.documents_required", "At least one uploaded document is required before review."));
        }

        return Result.Success();
    }

    private Result EnsureReadyForPublication()
    {
        if (OnboardingStatus != ProviderOnboardingStatus.Approved || Verification.Status != ProviderVerificationStatus.Approved)
        {
            return Result.Failure(new Error("parties.provider_profile.verification_required", "Providers must be approved before being publicly visible."));
        }

        if (PayoutReadiness != PayoutReadinessStatus.Ready)
        {
            return Result.Failure(new Error("parties.provider_profile.payout_required", "Providers must be payout ready before being publicly visible."));
        }

        if (coverageZones.Count == 0)
        {
            return Result.Failure(new Error("parties.provider_profile.coverage_required", "At least one coverage zone is required before publishing."));
        }

        return Result.Success();
    }

    private void TryPublishIfEligible(DateTime updatedUtc)
    {
        if (OnboardingStatus == ProviderOnboardingStatus.Approved &&
            Verification.Status == ProviderVerificationStatus.Approved &&
            PayoutReadiness == PayoutReadinessStatus.Ready &&
            coverageZones.Count > 0)
        {
            IsPubliclyVisible = true;
            UpdatedUtc = updatedUtc;
        }
    }

    private static string NormalizeSlug(string value) => string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim().ToLowerInvariant();

    private static string[] NormalizeCategories(IEnumerable<string> categoryCodes)
        => categoryCodes
            .Where(categoryCode => !string.IsNullOrWhiteSpace(categoryCode))
            .Select(categoryCode => categoryCode.Trim().ToUpperInvariant())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

    private static DateTime EnsureUtc(DateTime value, string paramName)
        => value.Kind == DateTimeKind.Utc ? value : throw new ArgumentException("Provider profile timestamps must use UTC.", paramName);
}

public sealed class UploadedDocument
{
    private UploadedDocument(
        string id,
        string ownerPartyId,
        string ownerType,
        UploadedDocumentType documentType,
        string fileName,
        string contentType,
        string storageKey,
        long contentLengthBytes,
        DocumentVerificationStatus verificationStatus,
        string? reviewNotes,
        string? reviewedByUserId,
        DateTime uploadedUtc,
        DateTime updatedUtc,
        DateTime? reviewedUtc)
    {
        Id = id;
        OwnerPartyId = ownerPartyId;
        OwnerType = ownerType;
        DocumentType = documentType;
        FileName = fileName;
        ContentType = contentType;
        StorageKey = storageKey;
        ContentLengthBytes = contentLengthBytes;
        VerificationStatus = verificationStatus;
        ReviewNotes = reviewNotes;
        ReviewedByUserId = reviewedByUserId;
        UploadedUtc = uploadedUtc;
        UpdatedUtc = updatedUtc;
        ReviewedUtc = reviewedUtc;
    }

    public string Id { get; }
    public string OwnerPartyId { get; }
    public string OwnerType { get; }
    public UploadedDocumentType DocumentType { get; }
    public string FileName { get; }
    public string ContentType { get; }
    public string StorageKey { get; }
    public long ContentLengthBytes { get; }
    public DocumentVerificationStatus VerificationStatus { get; private set; }
    public string? ReviewNotes { get; private set; }
    public string? ReviewedByUserId { get; private set; }
    public DateTime UploadedUtc { get; }
    public DateTime UpdatedUtc { get; private set; }
    public DateTime? ReviewedUtc { get; private set; }

    public static Result<UploadedDocument> Create(string id, string ownerPartyId, string ownerType, UploadedDocumentType documentType, string fileName, string contentType, string storageKey, long contentLengthBytes, DateTime uploadedUtc)
    {
        if (new[] { id, ownerPartyId, ownerType, fileName, contentType, storageKey }.Any(string.IsNullOrWhiteSpace))
        {
            return Result<UploadedDocument>.Failure(new Error("parties.uploaded_document.required", "Document metadata is incomplete."));
        }

        if (contentLengthBytes <= 0)
        {
            return Result<UploadedDocument>.Failure(new Error("parties.uploaded_document.content_length_required", "Document size must be greater than zero."));
        }

        if (uploadedUtc.Kind != DateTimeKind.Utc)
        {
            return Result<UploadedDocument>.Failure(new Error("parties.uploaded_document.uploaded_utc_required", "Document timestamps must use UTC."));
        }

        return Result<UploadedDocument>.Success(new UploadedDocument(
            id.Trim(),
            ownerPartyId.Trim(),
            ownerType.Trim(),
            documentType,
            fileName.Trim(),
            contentType.Trim(),
            storageKey.Trim(),
            contentLengthBytes,
            DocumentVerificationStatus.Pending,
            null,
            null,
            uploadedUtc,
            uploadedUtc,
            null));
    }

    public static UploadedDocument Rehydrate(
        string id,
        string ownerPartyId,
        string ownerType,
        UploadedDocumentType documentType,
        string fileName,
        string contentType,
        string storageKey,
        long contentLengthBytes,
        DocumentVerificationStatus verificationStatus,
        string? reviewNotes,
        string? reviewedByUserId,
        DateTime uploadedUtc,
        DateTime updatedUtc,
        DateTime? reviewedUtc)
        => new(
            id,
            ownerPartyId,
            ownerType,
            documentType,
            fileName,
            contentType,
            storageKey,
            contentLengthBytes,
            verificationStatus,
            string.IsNullOrWhiteSpace(reviewNotes) ? null : reviewNotes.Trim(),
            string.IsNullOrWhiteSpace(reviewedByUserId) ? null : reviewedByUserId.Trim(),
            EnsureUtc(uploadedUtc, nameof(uploadedUtc)),
            EnsureUtc(updatedUtc, nameof(updatedUtc)),
            reviewedUtc is null ? null : EnsureUtc(reviewedUtc.Value, nameof(reviewedUtc)));

    public Result MarkApproved(string reviewedByUserId, string? reviewNotes, DateTime reviewedUtc)
    {
        if (reviewedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("parties.uploaded_document.reviewed_utc_required", "Document review must use UTC."));
        }

        if (string.IsNullOrWhiteSpace(reviewedByUserId))
        {
            return Result.Failure(new Error("parties.uploaded_document.reviewer_required", "A reviewer user id is required."));
        }

        VerificationStatus = DocumentVerificationStatus.Approved;
        ReviewNotes = string.IsNullOrWhiteSpace(reviewNotes) ? null : reviewNotes.Trim();
        ReviewedByUserId = reviewedByUserId.Trim();
        ReviewedUtc = reviewedUtc;
        UpdatedUtc = reviewedUtc;
        return Result.Success();
    }

    public Result MarkRejected(string reviewedByUserId, string reviewNotes, DateTime reviewedUtc)
    {
        if (reviewedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("parties.uploaded_document.reviewed_utc_required", "Document review must use UTC."));
        }

        if (string.IsNullOrWhiteSpace(reviewedByUserId))
        {
            return Result.Failure(new Error("parties.uploaded_document.reviewer_required", "A reviewer user id is required."));
        }

        if (string.IsNullOrWhiteSpace(reviewNotes))
        {
            return Result.Failure(new Error("parties.uploaded_document.review_notes_required", "A rejection note is required."));
        }

        VerificationStatus = DocumentVerificationStatus.Rejected;
        ReviewNotes = reviewNotes.Trim();
        ReviewedByUserId = reviewedByUserId.Trim();
        ReviewedUtc = reviewedUtc;
        UpdatedUtc = reviewedUtc;
        return Result.Success();
    }

    private static DateTime EnsureUtc(DateTime value, string paramName)
        => value.Kind == DateTimeKind.Utc ? value : throw new ArgumentException("Document timestamps must use UTC.", paramName);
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

public sealed record ProviderPricingBasis
{
    public ProviderPricingBasis(string pricingModel, Money? startingPrice, string? unitLabel)
    {
        PricingModel = string.IsNullOrWhiteSpace(pricingModel) ? throw new ArgumentException("Pricing model is required.", nameof(pricingModel)) : pricingModel.Trim();
        StartingPrice = startingPrice;
        UnitLabel = string.IsNullOrWhiteSpace(unitLabel) ? null : unitLabel.Trim();
    }

    public string PricingModel { get; }
    public Money? StartingPrice { get; }
    public string? UnitLabel { get; }
    public bool IsUnspecified => string.Equals(PricingModel, "Unspecified", StringComparison.OrdinalIgnoreCase);

    public static ProviderPricingBasis Unspecified() => new("Unspecified", null, null);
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

public sealed class ProviderVerification
{
    private readonly List<string> documentIds = [];
    private readonly List<string> internalRiskNotes = [];

    private ProviderVerification(ProviderVerificationStatus status, DateTime requestedUtc, DateTime? submittedUtc, DateTime? reviewStartedUtc, DateTime? reviewedUtc, string? reviewedByUserId, string? reviewNotes, IEnumerable<string> documentIds, IEnumerable<string> internalRiskNotes)
    {
        Status = status;
        RequestedUtc = requestedUtc;
        SubmittedUtc = submittedUtc;
        ReviewStartedUtc = reviewStartedUtc;
        ReviewedUtc = reviewedUtc;
        ReviewedByUserId = reviewedByUserId;
        ReviewNotes = reviewNotes;
        this.documentIds.AddRange(documentIds.Where(documentId => !string.IsNullOrWhiteSpace(documentId)).Select(documentId => documentId.Trim()).Distinct(StringComparer.OrdinalIgnoreCase));
        this.internalRiskNotes.AddRange(internalRiskNotes.Where(note => !string.IsNullOrWhiteSpace(note)).Select(note => note.Trim()));
    }

    public ProviderVerificationStatus Status { get; private set; }
    public DateTime RequestedUtc { get; }
    public DateTime? SubmittedUtc { get; private set; }
    public DateTime? ReviewStartedUtc { get; private set; }
    public DateTime? ReviewedUtc { get; private set; }
    public string? ReviewedByUserId { get; private set; }
    public string? ReviewNotes { get; private set; }
    public IReadOnlyCollection<string> DocumentIds => documentIds;
    public IReadOnlyCollection<string> InternalRiskNotes => internalRiskNotes;

    public static ProviderVerification Pending(DateTime requestedUtc)
        => new(ProviderVerificationStatus.Pending, EnsureUtc(requestedUtc, nameof(requestedUtc)), null, null, null, null, null, Array.Empty<string>(), Array.Empty<string>());

    public static ProviderVerification Rehydrate(ProviderVerificationStatus status, DateTime requestedUtc, DateTime? submittedUtc, DateTime? reviewStartedUtc, DateTime? reviewedUtc, string? reviewedByUserId, string? reviewNotes, IEnumerable<string> documentIds, IEnumerable<string> internalRiskNotes)
        => new(
            status,
            EnsureUtc(requestedUtc, nameof(requestedUtc)),
            submittedUtc is null ? null : EnsureUtc(submittedUtc.Value, nameof(submittedUtc)),
            reviewStartedUtc is null ? null : EnsureUtc(reviewStartedUtc.Value, nameof(reviewStartedUtc)),
            reviewedUtc is null ? null : EnsureUtc(reviewedUtc.Value, nameof(reviewedUtc)),
            string.IsNullOrWhiteSpace(reviewedByUserId) ? null : reviewedByUserId.Trim(),
            string.IsNullOrWhiteSpace(reviewNotes) ? null : reviewNotes.Trim(),
            documentIds,
            internalRiskNotes);

    public Result AttachDocument(string documentId, DateTime updatedUtc)
    {
        if (string.IsNullOrWhiteSpace(documentId))
        {
            return Result.Failure(new Error("parties.provider_verification.document_id_required", "A document id is required."));
        }

        if (updatedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("parties.provider_verification.document_utc_required", "Document changes must use UTC."));
        }

        if (!documentIds.Contains(documentId, StringComparer.OrdinalIgnoreCase))
        {
            documentIds.Add(documentId.Trim());
        }

        if (Status == ProviderVerificationStatus.Approved)
        {
            Status = ProviderVerificationStatus.Pending;
            SubmittedUtc = null;
            ReviewStartedUtc = null;
            ReviewedUtc = null;
            ReviewedByUserId = null;
            ReviewNotes = "Provider documents changed and require another review.";
        }

        return Result.Success();
    }

    public Result SubmitForReview(DateTime submittedUtc)
    {
        if (submittedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("parties.provider_verification.submitted_utc_required", "Verification submission must use UTC."));
        }

        if (Status == ProviderVerificationStatus.Suspended)
        {
            return Result.Failure(new Error("parties.provider_verification.suspended", "Suspended providers cannot be resubmitted until an administrator reopens the review."));
        }

        if (documentIds.Count == 0)
        {
            return Result.Failure(new Error("parties.provider_verification.documents_required", "At least one document is required before submission."));
        }

        Status = ProviderVerificationStatus.Pending;
        SubmittedUtc = submittedUtc;
        ReviewStartedUtc = null;
        ReviewedUtc = null;
        ReviewedByUserId = null;
        ReviewNotes = null;
        return Result.Success();
    }

    public Result StartReview(string reviewerUserId, string? reviewNote, string? internalRiskNote, DateTime reviewedUtc)
    {
        if (reviewedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("parties.provider_verification.reviewed_utc_required", "Verification review must use UTC."));
        }

        if (string.IsNullOrWhiteSpace(reviewerUserId))
        {
            return Result.Failure(new Error("parties.provider_verification.reviewer_required", "A reviewer user id is required."));
        }

        if (SubmittedUtc is null)
        {
            return Result.Failure(new Error("parties.provider_verification.not_submitted", "The provider has not submitted verification for review yet."));
        }

        if (Status == ProviderVerificationStatus.Suspended)
        {
            return Result.Failure(new Error("parties.provider_verification.suspended", "Suspended providers cannot enter review."));
        }

        Status = ProviderVerificationStatus.UnderReview;
        ReviewStartedUtc = reviewedUtc;
        ReviewedByUserId = reviewerUserId.Trim();
        ReviewNotes = string.IsNullOrWhiteSpace(reviewNote) ? ReviewNotes : reviewNote.Trim();
        if (!string.IsNullOrWhiteSpace(internalRiskNote))
        {
            internalRiskNotes.Add(internalRiskNote.Trim());
        }

        return Result.Success();
    }

    public Result Approve(string reviewerUserId, string? reviewNote, string? internalRiskNote, DateTime approvedUtc)
    {
        if (approvedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("parties.provider_verification.reviewed_utc_required", "Verification approval must use UTC."));
        }

        if (string.IsNullOrWhiteSpace(reviewerUserId))
        {
            return Result.Failure(new Error("parties.provider_verification.reviewer_required", "A reviewer user id is required."));
        }

        if (SubmittedUtc is null)
        {
            return Result.Failure(new Error("parties.provider_verification.not_submitted", "The provider has not submitted verification for review yet."));
        }

        if (Status != ProviderVerificationStatus.Pending && Status != ProviderVerificationStatus.UnderReview)
        {
            return Result.Failure(new Error("parties.provider_verification.invalid_approval_state", "Only pending or under-review providers can be approved."));
        }

        Status = ProviderVerificationStatus.Approved;
        ReviewStartedUtc ??= approvedUtc;
        ReviewedUtc = approvedUtc;
        ReviewedByUserId = reviewerUserId.Trim();
        ReviewNotes = string.IsNullOrWhiteSpace(reviewNote) ? "Provider verification approved." : reviewNote.Trim();
        if (!string.IsNullOrWhiteSpace(internalRiskNote))
        {
            internalRiskNotes.Add(internalRiskNote.Trim());
        }

        return Result.Success();
    }

    public Result Reject(string reviewerUserId, string reviewNote, string? internalRiskNote, DateTime rejectedUtc)
    {
        if (rejectedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("parties.provider_verification.reviewed_utc_required", "Verification rejection must use UTC."));
        }

        if (string.IsNullOrWhiteSpace(reviewerUserId))
        {
            return Result.Failure(new Error("parties.provider_verification.reviewer_required", "A reviewer user id is required."));
        }

        if (string.IsNullOrWhiteSpace(reviewNote))
        {
            return Result.Failure(new Error("parties.provider_verification.review_notes_required", "A rejection note is required."));
        }

        if (SubmittedUtc is null)
        {
            return Result.Failure(new Error("parties.provider_verification.not_submitted", "The provider has not submitted verification for review yet."));
        }

        if (Status != ProviderVerificationStatus.Pending && Status != ProviderVerificationStatus.UnderReview)
        {
            return Result.Failure(new Error("parties.provider_verification.invalid_rejection_state", "Only pending or under-review providers can be rejected."));
        }

        Status = ProviderVerificationStatus.Rejected;
        ReviewStartedUtc ??= rejectedUtc;
        ReviewedUtc = rejectedUtc;
        ReviewedByUserId = reviewerUserId.Trim();
        ReviewNotes = reviewNote.Trim();
        if (!string.IsNullOrWhiteSpace(internalRiskNote))
        {
            internalRiskNotes.Add(internalRiskNote.Trim());
        }

        return Result.Success();
    }

    public Result Suspend(string reviewerUserId, string reviewNote, string? internalRiskNote, DateTime suspendedUtc)
    {
        if (suspendedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("parties.provider_verification.reviewed_utc_required", "Verification suspension must use UTC."));
        }

        if (string.IsNullOrWhiteSpace(reviewerUserId))
        {
            return Result.Failure(new Error("parties.provider_verification.reviewer_required", "A reviewer user id is required."));
        }

        if (string.IsNullOrWhiteSpace(reviewNote))
        {
            return Result.Failure(new Error("parties.provider_verification.review_notes_required", "A suspension note is required."));
        }

        if (Status == ProviderVerificationStatus.Suspended)
        {
            return Result.Failure(new Error("parties.provider_verification.already_suspended", "The provider is already suspended."));
        }

        Status = ProviderVerificationStatus.Suspended;
        ReviewedUtc = suspendedUtc;
        ReviewedByUserId = reviewerUserId.Trim();
        ReviewNotes = reviewNote.Trim();
        if (!string.IsNullOrWhiteSpace(internalRiskNote))
        {
            internalRiskNotes.Add(internalRiskNote.Trim());
        }

        return Result.Success();
    }

    public Result AddInternalRiskNote(string note, DateTime updatedUtc)
    {
        if (updatedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("parties.provider_verification.risk_note_utc_required", "Risk note updates must use UTC."));
        }

        if (string.IsNullOrWhiteSpace(note))
        {
            return Result.Failure(new Error("parties.provider_verification.risk_note_required", "A risk note is required."));
        }

        internalRiskNotes.Add(note.Trim());
        return Result.Success();
    }

    public ProviderVerification ReopenForChanges(DateTime updatedUtc, string? reviewNote)
    {
        EnsureUtc(updatedUtc, nameof(updatedUtc));
        Status = ProviderVerificationStatus.Pending;
        SubmittedUtc = null;
        ReviewStartedUtc = null;
        ReviewedUtc = null;
        ReviewedByUserId = null;
        ReviewNotes = string.IsNullOrWhiteSpace(reviewNote) ? null : reviewNote.Trim();
        return this;
    }

    private static DateTime EnsureUtc(DateTime value, string paramName)
        => value.Kind == DateTimeKind.Utc ? value : throw new ArgumentException("Verification timestamps must use UTC.", paramName);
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

public enum ProviderOnboardingStatus
{
    Draft = 1,
    InProgress = 2,
    Submitted = 3,
    UnderReview = 4,
    Approved = 5,
    ActionRequired = 6,
    Suspended = 7
}

public enum ProviderVerificationStatus
{
    Pending = 1,
    UnderReview = 2,
    Approved = 3,
    Rejected = 4,
    Suspended = 5
}

public enum PayoutReadinessStatus
{
    NotReady = 1,
    PendingRequirements = 2,
    Ready = 3,
    Restricted = 4
}

public enum UploadedDocumentType
{
    Identity = 1,
    License = 2,
    Certification = 3,
    AddressProof = 4,
    BankOrPayout = 5
}

public enum DocumentVerificationStatus
{
    Pending = 1,
    Approved = 2,
    Rejected = 3
}
