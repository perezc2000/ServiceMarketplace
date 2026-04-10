namespace ServiceMarketplace.Contracts.Parties;

public sealed record RegisterCustomerRequest(
    string Email,
    string Password,
    string DisplayName,
    string? IdempotencyKey);

public sealed record RegisterProviderRequest(
    string Email,
    string Password,
    string DisplayName,
    string PublicSlug,
    string PublicDisplayName,
    string LegalBusinessName,
    string TaxResidenceCountryCode,
    string BusinessType,
    string? IdempotencyKey);

public sealed record BootstrapAdminRequest(
    string Email,
    string Password,
    string DisplayName,
    string BootstrapSecret,
    string? IdempotencyKey);

public sealed record AddressInput(
    string Id,
    string Line1,
    string? Line2,
    string City,
    string Region,
    string PostalCode,
    string CountryCode,
    string AddressType);

public sealed record CoverageZoneInput(
    string ZoneCode,
    string DisplayName,
    decimal Latitude,
    decimal Longitude,
    int RadiusKilometers);

public sealed record PortfolioItemInput(
    string Id,
    string Title,
    string Summary);

public sealed record AvailabilityWindowInput(
    DayOfWeek DayOfWeek,
    TimeOnly StartsAtLocalTime,
    TimeOnly EndsAtLocalTime);

public sealed record TimeRangeInput(
    DateTime StartsAtUtc,
    DateTime EndsAtUtc);

public sealed record ProviderPricingBasisInput(
    string PricingModel,
    decimal? StartingPriceAmount,
    string? StartingPriceCurrency,
    string? UnitLabel);

public sealed record UploadProviderDocumentRequest(
    string DocumentType,
    string FileName,
    string ContentType,
    string StorageKey,
    long ContentLengthBytes,
    string? IdempotencyKey);

public sealed record SubmitProviderOnboardingRequest(
    string? IdempotencyKey);

public sealed record ReviewProviderVerificationRequest(
    string Action,
    string? ReviewNotes,
    string? InternalRiskNote,
    string[] ApprovedDocumentIds,
    string[] RejectedDocumentIds,
    string? IdempotencyKey);

public sealed record UpdateCustomerProfileRequest(
    string DisplayName,
    bool EmailEnabled,
    bool SmsEnabled,
    bool PushEnabled,
    string TimeZoneId,
    AddressInput[] Addresses);

public sealed record UpdateProviderProfileRequest(
    string DisplayName,
    string PublicSlug,
    string PublicDisplayName,
    string LegalBusinessName,
    string TaxResidenceCountryCode,
    string BusinessType,
    string[] ServiceCategoryCodes,
    ProviderPricingBasisInput PricingBasis,
    string PayoutReadiness,
    CoverageZoneInput[] CoverageZones,
    PortfolioItemInput[] PortfolioItems,
    AvailabilityWindowInput[] WeeklyWindows,
    TimeRangeInput[] BlockedPeriods);

public sealed record PartyProfileResponse(
    string UserId,
    string Email,
    string DisplayName,
    string? CustomerProfileId,
    string? ProviderProfileId,
    string? PublicSlug,
    string? PublicDisplayName,
    bool IsProviderVisible);

public sealed record CurrentUserProfileResponse(
    string UserId,
    string Email,
    string DisplayName,
    string? CustomerProfileId,
    string? ProviderProfileId,
    string[] Roles,
    string[] Permissions,
    bool EmailVerified,
    string? PublicSlug,
    string? PublicDisplayName,
    bool IsProviderVisible);

public sealed record ProviderDocumentResponse(
    string Id,
    string DocumentType,
    string FileName,
    string ContentType,
    string StorageKey,
    long ContentLengthBytes,
    string VerificationStatus,
    string? ReviewNotes,
    DateTime UploadedUtc,
    DateTime? ReviewedUtc);

public sealed record ProviderOnboardingResponse(
    string ProviderProfileId,
    string UserId,
    string DisplayName,
    string PublicSlug,
    string PublicDisplayName,
    string LegalBusinessName,
    string TaxResidenceCountryCode,
    string BusinessType,
    string[] ServiceCategoryCodes,
    ProviderPricingBasisInput PricingBasis,
    string OnboardingStatus,
    string VerificationStatus,
    string PayoutReadiness,
    bool IsProviderVisible,
    bool IsReadyForReview,
    string[] TrustBadges,
    string CustomerVisibleTrustSummary,
    string[] InternalRiskNotes,
    string? ReviewNotes,
    DateTime? SubmittedUtc,
    DateTime? ReviewStartedUtc,
    DateTime? ReviewedUtc,
    CoverageZoneInput[] CoverageZones,
    PortfolioItemInput[] PortfolioItems,
    AvailabilityWindowInput[] WeeklyWindows,
    TimeRangeInput[] BlockedPeriods,
    ProviderDocumentResponse[] Documents);

public sealed record ProviderReviewQueueItemResponse(
    string ProviderProfileId,
    string UserId,
    string Email,
    string DisplayName,
    string PublicSlug,
    string PublicDisplayName,
    string OnboardingStatus,
    string VerificationStatus,
    int DocumentCount,
    int PendingDocumentCount,
    DateTime UpdatedUtc,
    DateTime? SubmittedUtc);

public sealed record ProviderReviewSubmissionResponse(
    ProviderReviewQueueItemResponse QueueItem,
    ProviderOnboardingResponse Onboarding);

public sealed record ProviderPublicProfileResponse(
    string ProviderProfileId,
    string PublicSlug,
    string PublicDisplayName,
    string LegalBusinessName,
    string[] ServiceCategoryCodes,
    ProviderPricingBasisInput PricingBasis,
    CoverageZoneInput[] CoverageZones,
    PortfolioItemInput[] PortfolioItems,
    string[] TrustBadges,
    string CustomerVisibleTrustSummary,
    bool IsVerified);