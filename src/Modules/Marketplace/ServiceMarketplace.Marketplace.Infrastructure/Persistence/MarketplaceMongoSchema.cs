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
    public static string QuoteRequests(string prefix) => $"{prefix}_quote_requests";
    public static string Quotes(string prefix) => $"{prefix}_quotes";
    public static string Bookings(string prefix) => $"{prefix}_bookings";
    public static string Reviews(string prefix) => $"{prefix}_reviews";
    public static string RatingSummaries(string prefix) => $"{prefix}_rating_summaries";
    public static string BootstrapState(string prefix) => $"{prefix}_bootstrap_state";

    public static IReadOnlyCollection<CreateIndexModel<ServiceCategoryDocument>> BuildServiceCategoryIndexes() =>
    [
        new CreateIndexModel<ServiceCategoryDocument>(Builders<ServiceCategoryDocument>.IndexKeys.Ascending(document => document.Slug), new CreateIndexOptions { Unique = true, Name = "ux_marketplace_service_categories_slug" }),
        new CreateIndexModel<ServiceCategoryDocument>(Builders<ServiceCategoryDocument>.IndexKeys.Ascending(document => document.IsActive).Ascending(document => document.DisplayOrder), new CreateIndexOptions { Name = "ix_marketplace_service_categories_active_display_order" })
    ];

    public static IReadOnlyCollection<CreateIndexModel<ServiceOfferingDocument>> BuildServiceOfferingIndexes() =>
    [
        new CreateIndexModel<ServiceOfferingDocument>(Builders<ServiceOfferingDocument>.IndexKeys.Ascending(document => document.CategoryId).Ascending("CoverageZoneCodes").Ascending(document => document.Status), new CreateIndexOptions { Name = "ix_marketplace_service_offerings_category_zone_status" }),
        new CreateIndexModel<ServiceOfferingDocument>(Builders<ServiceOfferingDocument>.IndexKeys.Text(document => document.Title).Text(document => document.Summary).Text("SearchTags"), new CreateIndexOptions { Name = "tx_marketplace_service_offerings_search" }),
        new CreateIndexModel<ServiceOfferingDocument>(Builders<ServiceOfferingDocument>.IndexKeys.Ascending(document => document.ProviderId).Ascending(document => document.Status), new CreateIndexOptions { Name = "ix_marketplace_service_offerings_provider_status" })
    ];

    public static IReadOnlyCollection<CreateIndexModel<QuoteRequestDocument>> BuildQuoteRequestIndexes() =>
    [
        new CreateIndexModel<QuoteRequestDocument>(Builders<QuoteRequestDocument>.IndexKeys.Ascending(document => document.IdempotencyKey), new CreateIndexOptions { Unique = true, Name = "ux_marketplace_quote_requests_idempotency_key" }),
        new CreateIndexModel<QuoteRequestDocument>(Builders<QuoteRequestDocument>.IndexKeys.Ascending(document => document.CustomerId).Ascending(document => document.Status).Descending(document => document.CreatedUtc), new CreateIndexOptions { Name = "ix_marketplace_quote_requests_customer_status_created_utc" }),
        new CreateIndexModel<QuoteRequestDocument>(Builders<QuoteRequestDocument>.IndexKeys.Ascending(document => document.CategoryId).Ascending(document => document.CoverageZoneCode).Ascending(document => document.Status).Descending(document => document.CreatedUtc), new CreateIndexOptions { Name = "ix_marketplace_quote_requests_category_zone_status_created_utc" })
    ];

    public static IReadOnlyCollection<CreateIndexModel<QuoteDocument>> BuildQuoteIndexes() =>
    [
        new CreateIndexModel<QuoteDocument>(Builders<QuoteDocument>.IndexKeys.Ascending(document => document.QuoteRequestId).Ascending(document => document.ProviderId), new CreateIndexOptions { Unique = true, Name = "ux_marketplace_quotes_request_provider" }),
        new CreateIndexModel<QuoteDocument>(Builders<QuoteDocument>.IndexKeys.Ascending(document => document.ProviderId).Ascending(document => document.Status).Ascending(document => document.ExpiresAtUtc), new CreateIndexOptions { Name = "ix_marketplace_quotes_provider_status_expires_utc" }),
        new CreateIndexModel<QuoteDocument>(Builders<QuoteDocument>.IndexKeys.Ascending(document => document.QuoteRequestId).Ascending(document => document.Status), new CreateIndexOptions { Name = "ix_marketplace_quotes_request_status" })
    ];

    public static IReadOnlyCollection<CreateIndexModel<BookingDocument>> BuildBookingIndexes() =>
    [
        new CreateIndexModel<BookingDocument>(Builders<BookingDocument>.IndexKeys.Ascending(document => document.QuoteId), new CreateIndexOptions { Unique = true, Name = "ux_marketplace_bookings_quote_id" }),
        new CreateIndexModel<BookingDocument>(Builders<BookingDocument>.IndexKeys.Ascending(document => document.ProviderId).Ascending(document => document.Status).Ascending("ScheduledWindow.StartsAtUtc"), new CreateIndexOptions { Name = "ix_marketplace_bookings_provider_status_window_start" }),
        new CreateIndexModel<BookingDocument>(Builders<BookingDocument>.IndexKeys.Ascending(document => document.CustomerId).Ascending(document => document.Status).Ascending("ScheduledWindow.StartsAtUtc"), new CreateIndexOptions { Name = "ix_marketplace_bookings_customer_status_window_start" }),
        new CreateIndexModel<BookingDocument>(Builders<BookingDocument>.IndexKeys.Ascending(document => document.IdempotencyKey), new CreateIndexOptions { Unique = true, Sparse = true, Name = "ux_marketplace_bookings_idempotency_key" })
    ];

    public static IReadOnlyCollection<CreateIndexModel<ReviewDocument>> BuildReviewIndexes() =>
    [
        new CreateIndexModel<ReviewDocument>(Builders<ReviewDocument>.IndexKeys.Ascending(document => document.BookingId), new CreateIndexOptions { Unique = true, Name = "ux_marketplace_reviews_booking_id" }),
        new CreateIndexModel<ReviewDocument>(Builders<ReviewDocument>.IndexKeys.Ascending(document => document.ProviderId).Ascending(document => document.Status).Descending(document => document.PublishedUtc), new CreateIndexOptions { Name = "ix_marketplace_reviews_provider_status_published_utc" }),
        new CreateIndexModel<ReviewDocument>(Builders<ReviewDocument>.IndexKeys.Ascending(document => document.CustomerId).Descending(document => document.CreatedUtc), new CreateIndexOptions { Name = "ix_marketplace_reviews_customer_created_utc" })
    ];

    public static IReadOnlyCollection<CreateIndexModel<RatingSummaryDocument>> BuildRatingSummaryIndexes() =>
    [
        new CreateIndexModel<RatingSummaryDocument>(Builders<RatingSummaryDocument>.IndexKeys.Ascending(document => document.ProviderId), new CreateIndexOptions { Unique = true, Name = "ux_marketplace_rating_summaries_provider_id" })
    ];

    public static CreateIndexModel<ModuleBootstrapStateDocument> BuildBootstrapStateIndex(string prefix) =>
        new(Builders<ModuleBootstrapStateDocument>.IndexKeys.Ascending(document => document.ModuleName), new CreateIndexOptions { Unique = true, Name = $"ux_{prefix}_bootstrap_state_module_name" });
}

public sealed class ServiceCategoryDocument { [BsonId] public string Id { get; set; } = string.Empty; public string Slug { get; set; } = string.Empty; public string DisplayName { get; set; } = string.Empty; public string? ParentCategoryId { get; set; } public bool IsActive { get; set; } public int DisplayOrder { get; set; } public DateTime CreatedUtc { get; set; } public DateTime UpdatedUtc { get; set; } }
public sealed class ServiceOfferingDocument { [BsonId] public string Id { get; set; } = string.Empty; public string ProviderId { get; set; } = string.Empty; public string CategoryId { get; set; } = string.Empty; public string Title { get; set; } = string.Empty; public string Summary { get; set; } = string.Empty; public PricingModel PricingModel { get; set; } public MoneyDocument BasePrice { get; set; } = new(); public OfferingStatus Status { get; set; } public int MinimumLeadTimeHours { get; set; } public List<string> CoverageZoneCodes { get; set; } = []; public List<string> SearchTags { get; set; } = []; public DateTime CreatedUtc { get; set; } public DateTime UpdatedUtc { get; set; } public DateTime? PublishedUtc { get; set; } }
public sealed class QuoteRequestDocument { [BsonId] public string Id { get; set; } = string.Empty; public string CustomerId { get; set; } = string.Empty; public string CategoryId { get; set; } = string.Empty; public string CoverageZoneCode { get; set; } = string.Empty; public string Summary { get; set; } = string.Empty; public UtcDateTimeRangeDocument RequestedServiceWindow { get; set; } = new(); public QuoteRequestStatus Status { get; set; } public string IdempotencyKey { get; set; } = string.Empty; public List<string> RequestedProviderIds { get; set; } = []; public DateTime CreatedUtc { get; set; } public DateTime UpdatedUtc { get; set; } public DateTime? ClosedUtc { get; set; } }
public sealed class QuoteDocument { [BsonId] public string Id { get; set; } = string.Empty; public string QuoteRequestId { get; set; } = string.Empty; public string ProviderId { get; set; } = string.Empty; public string CustomerId { get; set; } = string.Empty; public MoneyDocument QuotedAmount { get; set; } = new(); public UtcDateTimeRangeDocument ProposedServiceWindow { get; set; } = new(); public QuoteStatus Status { get; set; } public DateTime ExpiresAtUtc { get; set; } public DateTime CreatedUtc { get; set; } public DateTime UpdatedUtc { get; set; } public DateTime? AcceptedUtc { get; set; } }
public sealed class BookingDocument { [BsonId] public string Id { get; set; } = string.Empty; public string QuoteId { get; set; } = string.Empty; public string QuoteRequestId { get; set; } = string.Empty; public string CustomerId { get; set; } = string.Empty; public string ProviderId { get; set; } = string.Empty; public UtcDateTimeRangeDocument ScheduledWindow { get; set; } = new(); public BookingStatus Status { get; set; } public List<BookingStatusHistoryDocument> History { get; set; } = []; public DateTime CreatedUtc { get; set; } public DateTime UpdatedUtc { get; set; } public string? IdempotencyKey { get; set; } }
public sealed class ReviewDocument { [BsonId] public string Id { get; set; } = string.Empty; public string BookingId { get; set; } = string.Empty; public string CustomerId { get; set; } = string.Empty; public string ProviderId { get; set; } = string.Empty; public int Rating { get; set; } public string Comment { get; set; } = string.Empty; public ReviewStatus Status { get; set; } public DateTime CreatedUtc { get; set; } public DateTime? PublishedUtc { get; set; } }
public sealed class RatingSummaryDocument { [BsonId] public string ProviderId { get; set; } = string.Empty; public decimal AverageRating { get; set; } public int TotalReviews { get; set; } public Dictionary<int, int> RatingCounts { get; set; } = []; public DateTime UpdatedUtc { get; set; } }
public sealed class MoneyDocument { public decimal Amount { get; set; } public string Currency { get; set; } = "USD"; }
public sealed class UtcDateTimeRangeDocument { public DateTime StartsAtUtc { get; set; } public DateTime EndsAtUtc { get; set; } }
public sealed class BookingStatusHistoryDocument { public BookingStatus Status { get; set; } public string ChangedByUserId { get; set; } = string.Empty; public string Reason { get; set; } = string.Empty; public DateTime ChangedUtc { get; set; } }
