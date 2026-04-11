using ServiceMarketplace.Marketplace.Domain;

namespace ServiceMarketplace.Marketplace.Application.Abstractions;

public sealed record ServiceOfferingSearchCriteria(
    string? Query,
    string? CategorySlug,
    string? CoverageZoneCode,
    decimal? MinimumPrice,
    decimal? MaximumPrice,
    int? AvailabilityDayOfWeek,
    decimal? MinimumRating,
    bool VerifiedOnly,
    bool InstantBookOnly,
    string SortBy,
    int Skip,
    int Take);

public sealed record ServiceOfferingSearchResult(
    IReadOnlyList<ServiceOfferingSearchDocument> Items,
    long TotalCount);

public sealed record ProviderDiscoveryProjection(
    string ProviderProfileId,
    string UserId,
    string PublicSlug,
    string PublicDisplayName,
    string BusinessName,
    IReadOnlyCollection<string> ServiceCategoryCodes,
    IReadOnlyCollection<ProviderCoverageSnapshot> CoverageZones,
    IReadOnlyCollection<int> AvailableDayOfWeeks,
    IReadOnlyCollection<string> TrustBadges,
    string CustomerVisibleTrustSummary,
    bool IsVerified,
    bool IsPubliclyVisible);

public sealed record ProviderCoverageSnapshot(
    string ZoneCode,
    string DisplayName);

public sealed record ServiceOfferingSearchDocument(
    string OfferingId,
    string ProviderId,
    string ProviderProfileId,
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
    decimal? PriceFloor,
    decimal? PriceCeiling,
    string Currency,
    int? EstimatedDurationMinutes,
    string[] CoverageZoneCodes,
    string[] CoverageZoneDisplayNames,
    int[] AvailableDayOfWeeks,
    string[] SearchTags,
    bool InstantBookEligible,
    bool QuoteRequired,
    bool IsVerified,
    string[] TrustBadges,
    string CustomerVisibleTrustSummary,
    decimal? AverageRating,
    int TotalReviews,
    int? AverageResponseMinutes,
    int? ResponseRatePercent,
    bool Searchable,
    DateTime UpdatedUtc,
    DateTime? PublishedUtc);

public sealed record BookingScheduleQuery(
    string PartyId,
    IReadOnlyCollection<BookingStatus> Statuses,
    DateTime? WindowStartUtc,
    DateTime? WindowEndUtc);

public interface IServiceCategoryRepository
{
    Task<ServiceCategory?> GetByIdAsync(string categoryId, CancellationToken cancellationToken);
    Task<ServiceCategory?> GetBySlugAsync(string slug, CancellationToken cancellationToken);
    Task<IReadOnlyList<ServiceCategory>> ListAllAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<ServiceCategory>> ListActiveAsync(CancellationToken cancellationToken);
    Task SaveAsync(ServiceCategory category, CancellationToken cancellationToken);
}

public interface IServiceOfferingRepository
{
    Task<ServiceOffering?> GetByIdAsync(string offeringId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ServiceOffering>> ListByProviderAsync(string providerId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ServiceOffering>> ListByCategoryAsync(string categoryId, CancellationToken cancellationToken);
    Task SaveAsync(ServiceOffering offering, CancellationToken cancellationToken);
}

public interface IServiceOfferingSearchRepository
{
    Task<ServiceOfferingSearchResult> SearchAsync(ServiceOfferingSearchCriteria criteria, CancellationToken cancellationToken);
    Task<ServiceOfferingSearchDocument?> GetByOfferingIdAsync(string offeringId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ServiceOfferingSearchDocument>> ListByProviderPublicSlugAsync(string providerPublicSlug, CancellationToken cancellationToken);
    Task ReplaceAsync(ServiceOfferingSearchDocument document, CancellationToken cancellationToken);
    Task ReplaceManyAsync(IEnumerable<ServiceOfferingSearchDocument> documents, CancellationToken cancellationToken);
    Task DeleteAsync(string offeringId, CancellationToken cancellationToken);
}

public interface IQuoteRequestRepository
{
    Task<QuoteRequest?> GetByIdAsync(string quoteRequestId, CancellationToken cancellationToken);
    Task<QuoteRequest?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken);
    Task<IReadOnlyList<QuoteRequest>> ListForCustomerAsync(string customerId, CancellationToken cancellationToken);
    Task SaveAsync(QuoteRequest quoteRequest, CancellationToken cancellationToken);
}

public interface IQuoteRepository
{
    Task<Quote?> GetByIdAsync(string quoteId, CancellationToken cancellationToken);
    Task<IReadOnlyList<Quote>> ListByQuoteRequestAsync(string quoteRequestId, CancellationToken cancellationToken);
    Task<IReadOnlyList<Quote>> ListActiveForProviderAsync(string providerId, CancellationToken cancellationToken);
    Task SaveAsync(Quote quote, CancellationToken cancellationToken);
}

public interface IBookingRepository
{
    Task<Booking?> GetByIdAsync(string bookingId, CancellationToken cancellationToken);
    Task<IReadOnlyList<Booking>> ListForProviderAsync(BookingScheduleQuery query, CancellationToken cancellationToken);
    Task<IReadOnlyList<Booking>> ListForCustomerAsync(BookingScheduleQuery query, CancellationToken cancellationToken);
    Task SaveAsync(Booking booking, CancellationToken cancellationToken);
}

public interface IReviewRepository
{
    Task<Review?> GetByBookingIdAsync(string bookingId, CancellationToken cancellationToken);
    Task<IReadOnlyList<Review>> ListPublishedForProviderAsync(string providerId, int take, CancellationToken cancellationToken);
    Task SaveAsync(Review review, CancellationToken cancellationToken);
}

public interface IRatingSummaryRepository
{
    Task<RatingSummary?> GetByProviderIdAsync(string providerId, CancellationToken cancellationToken);
    Task SaveAsync(RatingSummary summary, CancellationToken cancellationToken);
}
