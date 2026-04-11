namespace ServiceMarketplace.Contracts.Marketplace;

public sealed record UpsertServiceCategoryRequest(
    string Name,
    string Slug,
    string? ParentCategoryId,
    string? Vertical,
    string[] Tags,
    int SortOrder);

public sealed record ServiceCategoryResponse(
    string Id,
    string Name,
    string Slug,
    string? ParentCategoryId,
    bool IsActive,
    string? Vertical,
    string[] Tags,
    int SortOrder,
    DateTime CreatedUtc,
    DateTime UpdatedUtc);

public sealed record UpsertServiceOfferingRequest(
    string CategoryId,
    string Title,
    string Description,
    string PricingModel,
    decimal? BasePrice,
    decimal? MinPrice,
    decimal? MaxPrice,
    string Currency,
    int? EstimatedDurationMinutes,
    string ZoneApplicabilityMode,
    string AvailabilityApplicabilityMode,
    bool InstantBookEligible,
    bool QuoteRequired,
    string[] SearchTags);

public sealed record ChangeServiceOfferingStatusRequest(string Status);

public sealed record ProviderOfferingSummaryResponse(
    string Id,
    string ProviderId,
    string CategoryId,
    string CategoryName,
    string CategorySlug,
    string Title,
    string Description,
    string PricingModel,
    decimal? BasePrice,
    decimal? MinPrice,
    decimal? MaxPrice,
    string Currency,
    int? EstimatedDurationMinutes,
    string ZoneApplicabilityMode,
    string AvailabilityApplicabilityMode,
    bool InstantBookEligible,
    bool QuoteRequired,
    string Status,
    string[] SearchTags,
    DateTime CreatedUtc,
    DateTime UpdatedUtc,
    DateTime? PublishedUtc);

public sealed record SearchServiceOfferingsRequest(
    string? Query,
    string? CategorySlug,
    string? CoverageZoneCode,
    decimal? MinimumPrice,
    decimal? MaximumPrice,
    int? AvailabilityDayOfWeek,
    decimal? MinimumRating,
    bool VerifiedOnly,
    bool InstantBookOnly,
    string? SortBy,
    int Skip,
    int Take);

public sealed record ServiceOfferingSearchItemResponse(
    string OfferingId,
    string ProviderId,
    string ProviderPublicSlug,
    string ProviderDisplayName,
    string ProviderBusinessName,
    string CategoryId,
    string CategorySlug,
    string CategoryName,
    string Title,
    string Description,
    string PricingModel,
    decimal? BasePrice,
    decimal? MinPrice,
    decimal? MaxPrice,
    string Currency,
    int? EstimatedDurationMinutes,
    string[] CoverageZoneCodes,
    string[] CoverageZoneDisplayNames,
    string[] TrustBadges,
    bool IsVerified,
    bool InstantBookEligible,
    bool QuoteRequired,
    decimal? AverageRating,
    int TotalReviews,
    int? AverageResponseMinutes,
    int? ResponseRatePercent);

public sealed record SearchServiceOfferingsResponse(
    ServiceOfferingSearchItemResponse[] Items,
    int TotalCount,
    string? Query,
    string? CategorySlug,
    string? CoverageZoneCode,
    decimal? MinimumPrice,
    decimal? MaximumPrice,
    int? AvailabilityDayOfWeek,
    decimal? MinimumRating,
    bool VerifiedOnly,
    bool InstantBookOnly,
    string SortBy);

public sealed record MarketplaceProviderPublicProfileResponse(
    string ProviderId,
    string ProviderPublicSlug,
    string ProviderDisplayName,
    string ProviderBusinessName,
    string CustomerVisibleTrustSummary,
    string[] TrustBadges,
    bool IsVerified,
    string[] CoverageZoneCodes,
    string[] CoverageZoneDisplayNames,
    ProviderOfferingSummaryResponse[] Offerings,
    decimal? AverageRating,
    int TotalReviews,
    int? AverageResponseMinutes,
    int? ResponseRatePercent,
    string[] ReviewHighlights);
