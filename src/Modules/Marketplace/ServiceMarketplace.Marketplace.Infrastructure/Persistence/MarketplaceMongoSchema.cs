using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using ServiceMarketplace.Marketplace.Domain;
using ServiceMarketplace.SharedKernel.Diagnostics;
using ServiceMarketplace.SharedKernel.Primitives;

namespace ServiceMarketplace.Marketplace.Infrastructure.Persistence;

public static class MarketplaceMongoSchema
{
    public static string ServiceCategories(string prefix) => $"{prefix}_service_categories";
    public static string ServiceOfferings(string prefix) => $"{prefix}_service_offerings";
    public static string ServiceOfferingSearchDocuments(string prefix) => $"{prefix}_service_offering_search";
    public static string QuoteRequests(string prefix) => $"{prefix}_quote_requests";
    public static string Quotes(string prefix) => $"{prefix}_quotes";
    public static string QuoteAcceptances(string prefix) => $"{prefix}_quote_acceptances";
    public static string Bookings(string prefix) => $"{prefix}_bookings";
    public static string Reviews(string prefix) => $"{prefix}_reviews";
    public static string RatingSummaries(string prefix) => $"{prefix}_rating_summaries";
    public static string BootstrapState(string prefix) => $"{prefix}_bootstrap_state";

    public static IReadOnlyCollection<CreateIndexModel<ServiceCategoryDocument>> BuildServiceCategoryIndexes() =>
    [
        new CreateIndexModel<ServiceCategoryDocument>(Builders<ServiceCategoryDocument>.IndexKeys.Ascending(document => document.Slug), new CreateIndexOptions { Unique = true, Name = "ux_marketplace_service_categories_slug" }),
        new CreateIndexModel<ServiceCategoryDocument>(Builders<ServiceCategoryDocument>.IndexKeys.Ascending(document => document.ParentCategoryId).Ascending(document => document.IsActive).Ascending(document => document.SortOrder), new CreateIndexOptions { Name = "ix_marketplace_service_categories_parent_active_sort" })
    ];

    public static IReadOnlyCollection<CreateIndexModel<ServiceOfferingDocument>> BuildServiceOfferingIndexes() =>
    [
        new CreateIndexModel<ServiceOfferingDocument>(Builders<ServiceOfferingDocument>.IndexKeys.Ascending(document => document.ProviderId).Ascending(document => document.Status).Descending(document => document.UpdatedUtc), new CreateIndexOptions { Name = "ix_marketplace_service_offerings_provider_status_updated_utc" }),
        new CreateIndexModel<ServiceOfferingDocument>(Builders<ServiceOfferingDocument>.IndexKeys.Ascending(document => document.CategoryId).Ascending(document => document.Status), new CreateIndexOptions { Name = "ix_marketplace_service_offerings_category_status" })
    ];

    public static IReadOnlyCollection<CreateIndexModel<ServiceOfferingSearchDocumentMongo>> BuildServiceOfferingSearchIndexes() =>
    [
        new CreateIndexModel<ServiceOfferingSearchDocumentMongo>(Builders<ServiceOfferingSearchDocumentMongo>.IndexKeys.Ascending(document => document.CategorySlug).Ascending(document => document.Searchable), new CreateIndexOptions { Name = "ix_marketplace_offering_search_category_searchable" }),
        new CreateIndexModel<ServiceOfferingSearchDocumentMongo>(Builders<ServiceOfferingSearchDocumentMongo>.IndexKeys.Ascending(document => document.CategoryId).Ascending("CoverageZoneCodes").Ascending(document => document.Searchable), new CreateIndexOptions { Name = "ix_marketplace_offering_search_category_zone_searchable" }),
        new CreateIndexModel<ServiceOfferingSearchDocumentMongo>(Builders<ServiceOfferingSearchDocumentMongo>.IndexKeys.Ascending(document => document.ProviderId).Ascending(document => document.Searchable), new CreateIndexOptions { Name = "ix_marketplace_offering_search_provider_id_searchable" }),
        new CreateIndexModel<ServiceOfferingSearchDocumentMongo>(Builders<ServiceOfferingSearchDocumentMongo>.IndexKeys.Ascending("CoverageZoneCodes").Ascending(document => document.Searchable), new CreateIndexOptions { Name = "ix_marketplace_offering_search_zone_searchable" }),
        new CreateIndexModel<ServiceOfferingSearchDocumentMongo>(Builders<ServiceOfferingSearchDocumentMongo>.IndexKeys.Ascending(document => document.ProviderPublicSlug).Ascending(document => document.Searchable), new CreateIndexOptions { Name = "ix_marketplace_offering_search_provider_slug_status" }),
        new CreateIndexModel<ServiceOfferingSearchDocumentMongo>(Builders<ServiceOfferingSearchDocumentMongo>.IndexKeys.Ascending(document => document.PriceFloor).Ascending(document => document.PriceCeiling), new CreateIndexOptions { Name = "ix_marketplace_offering_search_price" }),
        new CreateIndexModel<ServiceOfferingSearchDocumentMongo>(Builders<ServiceOfferingSearchDocumentMongo>.IndexKeys.Ascending(document => document.IsVerified).Ascending(document => document.InstantBookEligible), new CreateIndexOptions { Name = "ix_marketplace_offering_search_verified_instant" }),
        new CreateIndexModel<ServiceOfferingSearchDocumentMongo>(Builders<ServiceOfferingSearchDocumentMongo>.IndexKeys.Text(document => document.Title).Text(document => document.Description).Text(document => document.ProviderDisplayName).Text(document => document.CategoryName).Text("SearchTags"), new CreateIndexOptions { Name = "tx_marketplace_offering_search_text" })
    ];

    public static IReadOnlyCollection<CreateIndexModel<QuoteRequestDocument>> BuildQuoteRequestIndexes() =>
    [
        new CreateIndexModel<QuoteRequestDocument>(Builders<QuoteRequestDocument>.IndexKeys.Ascending(document => document.IdempotencyKey), new CreateIndexOptions { Unique = true, Name = "ux_marketplace_quote_requests_idempotency_key" }),
        new CreateIndexModel<QuoteRequestDocument>(Builders<QuoteRequestDocument>.IndexKeys.Ascending(document => document.CustomerId).Ascending(document => document.Status).Descending(document => document.SubmittedUtc), new CreateIndexOptions { Name = "ix_marketplace_quote_requests_customer_status_submitted_utc" }),
        new CreateIndexModel<QuoteRequestDocument>(Builders<QuoteRequestDocument>.IndexKeys.Ascending("RequestedProviderIds").Ascending(document => document.Status).Descending(document => document.SubmittedUtc), new CreateIndexOptions { Name = "ix_marketplace_quote_requests_provider_status_submitted_utc" }),
        new CreateIndexModel<QuoteRequestDocument>(Builders<QuoteRequestDocument>.IndexKeys.Ascending(document => document.CategoryId).Ascending(document => document.CoverageZoneCode).Ascending(document => document.Status).Descending(document => document.SubmittedUtc), new CreateIndexOptions { Name = "ix_marketplace_quote_requests_category_zone_status_submitted_utc" })
    ];

    public static IReadOnlyCollection<CreateIndexModel<QuoteDocument>> BuildQuoteIndexes() =>
    [
        new CreateIndexModel<QuoteDocument>(Builders<QuoteDocument>.IndexKeys.Ascending(document => document.QuoteRequestId).Ascending(document => document.ProviderId), new CreateIndexOptions { Unique = true, Name = "ux_marketplace_quotes_request_provider" }),
        new CreateIndexModel<QuoteDocument>(Builders<QuoteDocument>.IndexKeys.Ascending(document => document.IdempotencyKey), new CreateIndexOptions { Unique = true, Name = "ux_marketplace_quotes_idempotency_key" }),
        new CreateIndexModel<QuoteDocument>(Builders<QuoteDocument>.IndexKeys.Ascending(document => document.ProviderId).Ascending(document => document.Status).Descending(document => document.SubmittedUtc), new CreateIndexOptions { Name = "ix_marketplace_quotes_provider_status_submitted_utc" }),
        new CreateIndexModel<QuoteDocument>(Builders<QuoteDocument>.IndexKeys.Ascending(document => document.QuoteRequestId).Ascending(document => document.Status), new CreateIndexOptions { Name = "ix_marketplace_quotes_request_status" })
    ];

    public static IReadOnlyCollection<CreateIndexModel<QuoteAcceptanceDocument>> BuildQuoteAcceptanceIndexes() =>
    [
        new CreateIndexModel<QuoteAcceptanceDocument>(Builders<QuoteAcceptanceDocument>.IndexKeys.Ascending(document => document.QuoteRequestId), new CreateIndexOptions { Unique = true, Name = "ux_marketplace_quote_acceptances_quote_request_id" }),
        new CreateIndexModel<QuoteAcceptanceDocument>(Builders<QuoteAcceptanceDocument>.IndexKeys.Ascending(document => document.QuoteRequestId).Ascending(document => document.IdempotencyKey), new CreateIndexOptions { Unique = true, Name = "ux_marketplace_quote_acceptances_request_idempotency_key" })
    ];

    public static IReadOnlyCollection<CreateIndexModel<BookingDocument>> BuildBookingIndexes() =>
    [
        new CreateIndexModel<BookingDocument>(Builders<BookingDocument>.IndexKeys.Ascending(document => document.QuoteId), new CreateIndexOptions { Unique = true, Name = "ux_marketplace_bookings_quote_id" }),
        new CreateIndexModel<BookingDocument>(Builders<BookingDocument>.IndexKeys.Ascending(document => document.IdempotencyKey), new CreateIndexOptions { Unique = true, Sparse = true, Name = "ux_marketplace_bookings_idempotency_key" })
    ];

    public static IReadOnlyCollection<CreateIndexModel<ReviewDocument>> BuildReviewIndexes() =>
    [
        new CreateIndexModel<ReviewDocument>(Builders<ReviewDocument>.IndexKeys.Ascending(document => document.BookingId), new CreateIndexOptions { Unique = true, Name = "ux_marketplace_reviews_booking_id" }),
        new CreateIndexModel<ReviewDocument>(Builders<ReviewDocument>.IndexKeys.Ascending(document => document.ProviderId).Ascending(document => document.Status).Descending(document => document.PublishedUtc), new CreateIndexOptions { Name = "ix_marketplace_reviews_provider_status_published_utc" }),
        new CreateIndexModel<ReviewDocument>(Builders<ReviewDocument>.IndexKeys.Ascending(document => document.CustomerId).Descending(document => document.CreatedUtc), new CreateIndexOptions { Name = "ix_marketplace_reviews_customer_created_utc" })
    ];

    public static IReadOnlyCollection<CreateIndexModel<RatingSummaryDocument>> BuildRatingSummaryIndexes() => [];

    public static CreateIndexModel<ModuleBootstrapStateDocument> BuildBootstrapStateIndex(string prefix) =>
        new(Builders<ModuleBootstrapStateDocument>.IndexKeys.Ascending(document => document.ModuleName), new CreateIndexOptions { Unique = true, Name = $"ux_{prefix}_bootstrap_state_module_name" });
}

public sealed class ServiceCategoryDocument { [BsonId] public string Id { get; set; } = string.Empty; public string Name { get; set; } = string.Empty; public string Slug { get; set; } = string.Empty; public string? ParentCategoryId { get; set; } public bool IsActive { get; set; } public string? Vertical { get; set; } public List<string> Tags { get; set; } = []; public int SortOrder { get; set; } public DateTime CreatedUtc { get; set; } public DateTime UpdatedUtc { get; set; } }
public sealed class ServiceOfferingDocument { [BsonId] public string Id { get; set; } = string.Empty; public string ProviderId { get; set; } = string.Empty; public string CategoryId { get; set; } = string.Empty; public string Title { get; set; } = string.Empty; public string Description { get; set; } = string.Empty; public ServiceOfferingPricingModel PricingModel { get; set; } public decimal? BasePrice { get; set; } public decimal? MinPrice { get; set; } public decimal? MaxPrice { get; set; } public string Currency { get; set; } = "USD"; public int? EstimatedDurationMinutes { get; set; } public ZoneApplicabilityMode ZoneApplicabilityMode { get; set; } public AvailabilityApplicabilityMode AvailabilityApplicabilityMode { get; set; } public bool InstantBookEligible { get; set; } public bool QuoteRequired { get; set; } public ServiceOfferingStatus Status { get; set; } public List<string> SearchTags { get; set; } = []; public DateTime CreatedUtc { get; set; } public DateTime UpdatedUtc { get; set; } public DateTime? PublishedUtc { get; set; } }
public sealed class ServiceOfferingSearchDocumentMongo { [BsonId] public string OfferingId { get; set; } = string.Empty; public string ProviderId { get; set; } = string.Empty; public string ProviderUserId { get; set; } = string.Empty; public string ProviderProfileId { get; set; } = string.Empty; public string ProviderPublicSlug { get; set; } = string.Empty; public string ProviderDisplayName { get; set; } = string.Empty; public string ProviderBusinessName { get; set; } = string.Empty; public string CategoryId { get; set; } = string.Empty; public string CategorySlug { get; set; } = string.Empty; public string CategoryName { get; set; } = string.Empty; public string Title { get; set; } = string.Empty; public string Description { get; set; } = string.Empty; public string PricingModel { get; set; } = string.Empty; public decimal? BasePrice { get; set; } public decimal? MinPrice { get; set; } public decimal? MaxPrice { get; set; } public decimal? PriceFloor { get; set; } public decimal? PriceCeiling { get; set; } public string Currency { get; set; } = "USD"; public int? EstimatedDurationMinutes { get; set; } public List<string> CoverageZoneCodes { get; set; } = []; public List<string> CoverageZoneDisplayNames { get; set; } = []; public List<int> AvailableDayOfWeeks { get; set; } = []; public List<string> SearchTags { get; set; } = []; public bool InstantBookEligible { get; set; } public bool QuoteRequired { get; set; } public bool IsVerified { get; set; } public List<string> TrustBadges { get; set; } = []; public string CustomerVisibleTrustSummary { get; set; } = string.Empty; public decimal? AverageRating { get; set; } public int TotalReviews { get; set; } public int? AverageResponseMinutes { get; set; } public int? ResponseRatePercent { get; set; } public bool Searchable { get; set; } public DateTime UpdatedUtc { get; set; } public DateTime? PublishedUtc { get; set; } }
public sealed class QuoteRequestDocument { [BsonId] public string Id { get; set; } = string.Empty; public string CustomerId { get; set; } = string.Empty; public string CustomerUserId { get; set; } = string.Empty; public string CategoryId { get; set; } = string.Empty; public string? OfferingId { get; set; } public string CoverageZoneCode { get; set; } = string.Empty; public UtcDateTimeRangeDocument PreferredServiceWindow { get; set; } = new(); public string Description { get; set; } = string.Empty; public QuoteRequestUrgency Urgency { get; set; } public decimal? BudgetMin { get; set; } public decimal? BudgetMax { get; set; } public string Currency { get; set; } = "USD"; public QuoteRequestStatus Status { get; set; } public string IdempotencyKey { get; set; } = string.Empty; public List<string> RequestedProviderIds { get; set; } = []; public List<string> RequestedProviderUserIds { get; set; } = []; public List<string> AttachmentStorageKeys { get; set; } = []; public DateTime SubmittedUtc { get; set; } public DateTime UpdatedUtc { get; set; } public DateTime? ExpiresAtUtc { get; set; } public DateTime? ClosedUtc { get; set; } public string? AcceptedQuoteId { get; set; } }
public sealed class QuoteDocument { [BsonId] public string Id { get; set; } = string.Empty; public string QuoteRequestId { get; set; } = string.Empty; public string ProviderId { get; set; } = string.Empty; public string ProviderUserId { get; set; } = string.Empty; public string CustomerId { get; set; } = string.Empty; public string CustomerUserId { get; set; } = string.Empty; public MoneyDocument PriceEstimate { get; set; } = new(); public UtcDateTimeRangeDocument TimelineEstimate { get; set; } = new(); public string Notes { get; set; } = string.Empty; public bool VisitRequired { get; set; } public QuoteStatus Status { get; set; } public string IdempotencyKey { get; set; } = string.Empty; public DateTime SubmittedUtc { get; set; } public DateTime UpdatedUtc { get; set; } public DateTime? AcceptedUtc { get; set; } public DateTime? RejectedUtc { get; set; } }
public sealed class QuoteAcceptanceDocument { [BsonId] public string Id { get; set; } = string.Empty; public string QuoteRequestId { get; set; } = string.Empty; public string CustomerId { get; set; } = string.Empty; public string QuoteId { get; set; } = string.Empty; public string BookingId { get; set; } = string.Empty; public string IdempotencyKey { get; set; } = string.Empty; public DateTime CreatedUtc { get; set; } }
public sealed class BookingDocument { [BsonId] public string Id { get; set; } = string.Empty; public string QuoteId { get; set; } = string.Empty; public string QuoteRequestId { get; set; } = string.Empty; public string CustomerId { get; set; } = string.Empty; public string ProviderId { get; set; } = string.Empty; public UtcDateTimeRangeDocument ScheduledWindow { get; set; } = new(); public BookingStatus Status { get; set; } public DateTime CreatedUtc { get; set; } public string? IdempotencyKey { get; set; } }
public sealed class ReviewDocument { [BsonId] public string Id { get; set; } = string.Empty; public string BookingId { get; set; } = string.Empty; public string CustomerId { get; set; } = string.Empty; public string ProviderId { get; set; } = string.Empty; public int Rating { get; set; } public string Comment { get; set; } = string.Empty; public ReviewStatus Status { get; set; } public DateTime CreatedUtc { get; set; } public DateTime? PublishedUtc { get; set; } }
public sealed class RatingSummaryDocument { [BsonId] public string ProviderId { get; set; } = string.Empty; public decimal AverageRating { get; set; } public int TotalReviews { get; set; } public Dictionary<int, int> RatingCounts { get; set; } = []; public DateTime UpdatedUtc { get; set; } }
public sealed class MoneyDocument { public decimal Amount { get; set; } public string Currency { get; set; } = "USD"; }
public sealed class UtcDateTimeRangeDocument { public DateTime StartsAtUtc { get; set; } public DateTime EndsAtUtc { get; set; } }
