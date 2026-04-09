using Microsoft.Extensions.Options;
using MongoDB.Driver;
using ServiceMarketplace.Marketplace.Application.Abstractions;
using ServiceMarketplace.Marketplace.Domain;
using ServiceMarketplace.SharedKernel.Configuration;
using ServiceMarketplace.SharedKernel.Primitives;

namespace ServiceMarketplace.Marketplace.Infrastructure.Persistence;

public sealed class MongoServiceCategoryRepository(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : IServiceCategoryRepository
{
    private IMongoCollection<ServiceCategoryDocument> Collection => database.GetCollection<ServiceCategoryDocument>(MarketplaceMongoSchema.ServiceCategories(mongoOptions.Value.CollectionPrefix));
    public async Task<ServiceCategory?> GetByIdAsync(string categoryId, CancellationToken cancellationToken) => MapOrDefault(await Collection.Find(document => document.Id == categoryId).FirstOrDefaultAsync(cancellationToken));
    public async Task<ServiceCategory?> GetBySlugAsync(string slug, CancellationToken cancellationToken) => MapOrDefault(await Collection.Find(document => document.Slug == slug.Trim().ToLowerInvariant()).FirstOrDefaultAsync(cancellationToken));
    public async Task<IReadOnlyList<ServiceCategory>> ListActiveAsync(CancellationToken cancellationToken) => (await Collection.Find(document => document.IsActive).SortBy(document => document.DisplayOrder).ToListAsync(cancellationToken)).Select(Map).ToList();
    public Task SaveAsync(ServiceCategory category, CancellationToken cancellationToken) => Collection.ReplaceOneAsync(document => document.Id == category.Id, Map(category), new ReplaceOptions { IsUpsert = true }, cancellationToken);
    private static ServiceCategory? MapOrDefault(ServiceCategoryDocument? document) => document is null ? null : Map(document);
    private static ServiceCategory Map(ServiceCategoryDocument document) { var result = ServiceCategory.Create(document.Id, document.Slug, document.DisplayName, document.ParentCategoryId, document.DisplayOrder, EnsureUtc(document.CreatedUtc)); var category = result.Value!; category.Rename(document.DisplayName, document.Slug, EnsureUtc(document.UpdatedUtc)); category.SetActive(document.IsActive, EnsureUtc(document.UpdatedUtc)); return category; }
    private static ServiceCategoryDocument Map(ServiceCategory category) => new() { Id = category.Id, Slug = category.Slug, DisplayName = category.DisplayName, ParentCategoryId = category.ParentCategoryId, IsActive = category.IsActive, DisplayOrder = category.DisplayOrder, CreatedUtc = EnsureUtc(category.CreatedUtc), UpdatedUtc = EnsureUtc(category.UpdatedUtc) };
    private static DateTime EnsureUtc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}

public sealed class MongoServiceOfferingRepository(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : IServiceOfferingRepository
{
    private IMongoCollection<ServiceOfferingDocument> Collection => database.GetCollection<ServiceOfferingDocument>(MarketplaceMongoSchema.ServiceOfferings(mongoOptions.Value.CollectionPrefix));
    public async Task<ServiceOffering?> GetByIdAsync(string offeringId, CancellationToken cancellationToken) => MapOrDefault(await Collection.Find(document => document.Id == offeringId).FirstOrDefaultAsync(cancellationToken));
    public async Task<IReadOnlyList<ServiceOffering>> SearchAsync(ServiceOfferingSearchCriteria criteria, CancellationToken cancellationToken)
    {
        var builder = Builders<ServiceOfferingDocument>.Filter;
        var filter = builder.Eq(document => document.CategoryId, criteria.CategoryId) & builder.Eq(document => document.Status, OfferingStatus.Published) & builder.Eq("CoverageZoneCodes", criteria.CoverageZoneCode.Trim().ToUpperInvariant());
        if (criteria.MinimumPrice.HasValue) filter &= builder.Gte("BasePrice.Amount", criteria.MinimumPrice.Value);
        if (criteria.MaximumPrice.HasValue) filter &= builder.Lte("BasePrice.Amount", criteria.MaximumPrice.Value);
        if (criteria.SearchTags.Count > 0) filter &= builder.All(document => document.SearchTags, criteria.SearchTags.Select(tag => tag.Trim().ToLowerInvariant()));
        var documents = await Collection.Find(filter).SortBy(document => document.Title).ToListAsync(cancellationToken);
        return documents.Select(Map).ToList();
    }
    public Task SaveAsync(ServiceOffering offering, CancellationToken cancellationToken) => Collection.ReplaceOneAsync(document => document.Id == offering.Id, Map(offering), new ReplaceOptions { IsUpsert = true }, cancellationToken);
    private static ServiceOffering? MapOrDefault(ServiceOfferingDocument? document) => document is null ? null : Map(document);
    private static ServiceOffering Map(ServiceOfferingDocument document) { var result = ServiceOffering.Create(document.Id, document.ProviderId, document.CategoryId, document.Title, document.Summary, document.PricingModel, Map(document.BasePrice), document.MinimumLeadTimeHours, document.CoverageZoneCodes, document.SearchTags, EnsureUtc(document.CreatedUtc)); var offering = result.Value!; if (document.Status == OfferingStatus.Published && document.PublishedUtc.HasValue) offering.Publish(EnsureUtc(document.PublishedUtc.Value)); if (document.Status == OfferingStatus.Archived) offering.Archive(EnsureUtc(document.UpdatedUtc)); return offering; }
    private static ServiceOfferingDocument Map(ServiceOffering offering) => new() { Id = offering.Id, ProviderId = offering.ProviderId, CategoryId = offering.CategoryId, Title = offering.Title, Summary = offering.Summary, PricingModel = offering.PricingModel, BasePrice = Map(offering.BasePrice), Status = offering.Status, MinimumLeadTimeHours = offering.MinimumLeadTimeHours, CoverageZoneCodes = offering.CoverageZoneCodes.ToList(), SearchTags = offering.SearchTags.ToList(), CreatedUtc = EnsureUtc(offering.CreatedUtc), UpdatedUtc = EnsureUtc(offering.UpdatedUtc), PublishedUtc = offering.PublishedUtc };
    private static Money Map(MoneyDocument money) => new(money.Amount, money.Currency);
    private static MoneyDocument Map(Money money) => new() { Amount = money.Amount, Currency = money.Currency };
    private static DateTime EnsureUtc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}

public sealed class MongoQuoteRequestRepository(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : IQuoteRequestRepository
{
    private IMongoCollection<QuoteRequestDocument> Collection => database.GetCollection<QuoteRequestDocument>(MarketplaceMongoSchema.QuoteRequests(mongoOptions.Value.CollectionPrefix));
    public async Task<QuoteRequest?> GetByIdAsync(string quoteRequestId, CancellationToken cancellationToken) => MapOrDefault(await Collection.Find(document => document.Id == quoteRequestId).FirstOrDefaultAsync(cancellationToken));
    public async Task<QuoteRequest?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken) => MapOrDefault(await Collection.Find(document => document.IdempotencyKey == idempotencyKey).FirstOrDefaultAsync(cancellationToken));
    public async Task<IReadOnlyList<QuoteRequest>> ListForCustomerAsync(string customerId, CancellationToken cancellationToken) => (await Collection.Find(document => document.CustomerId == customerId).SortByDescending(document => document.CreatedUtc).ToListAsync(cancellationToken)).Select(Map).ToList();
    public Task SaveAsync(QuoteRequest quoteRequest, CancellationToken cancellationToken) => Collection.ReplaceOneAsync(document => document.Id == quoteRequest.Id, Map(quoteRequest), new ReplaceOptions { IsUpsert = true }, cancellationToken);
    private static QuoteRequest? MapOrDefault(QuoteRequestDocument? document) => document is null ? null : Map(document);
    private static QuoteRequest Map(QuoteRequestDocument document) { var result = QuoteRequest.Create(document.Id, document.CustomerId, document.CategoryId, document.CoverageZoneCode, document.Summary, Map(document.RequestedServiceWindow), document.IdempotencyKey, document.RequestedProviderIds, EnsureUtc(document.CreatedUtc)); var quoteRequest = result.Value!; if (document.Status == QuoteRequestStatus.Cancelled && document.ClosedUtc.HasValue) quoteRequest.Cancel(EnsureUtc(document.ClosedUtc.Value)); if (document.Status == QuoteRequestStatus.Fulfilled && document.ClosedUtc.HasValue) quoteRequest.Close(EnsureUtc(document.ClosedUtc.Value)); return quoteRequest; }
    private static QuoteRequestDocument Map(QuoteRequest quoteRequest) => new() { Id = quoteRequest.Id, CustomerId = quoteRequest.CustomerId, CategoryId = quoteRequest.CategoryId, CoverageZoneCode = quoteRequest.CoverageZoneCode, Summary = quoteRequest.Summary, RequestedServiceWindow = Map(quoteRequest.RequestedServiceWindow), Status = quoteRequest.Status, IdempotencyKey = quoteRequest.IdempotencyKey, RequestedProviderIds = quoteRequest.RequestedProviderIds.ToList(), CreatedUtc = EnsureUtc(quoteRequest.CreatedUtc), UpdatedUtc = EnsureUtc(quoteRequest.UpdatedUtc), ClosedUtc = quoteRequest.ClosedUtc };
    private static UtcDateTimeRange Map(UtcDateTimeRangeDocument range) => new(EnsureUtc(range.StartsAtUtc), EnsureUtc(range.EndsAtUtc));
    private static UtcDateTimeRangeDocument Map(UtcDateTimeRange range) => new() { StartsAtUtc = EnsureUtc(range.StartsAtUtc), EndsAtUtc = EnsureUtc(range.EndsAtUtc) };
    private static DateTime EnsureUtc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}

public sealed class MongoQuoteRepository(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : IQuoteRepository
{
    private IMongoCollection<QuoteDocument> Collection => database.GetCollection<QuoteDocument>(MarketplaceMongoSchema.Quotes(mongoOptions.Value.CollectionPrefix));
    public async Task<Quote?> GetByIdAsync(string quoteId, CancellationToken cancellationToken) => MapOrDefault(await Collection.Find(document => document.Id == quoteId).FirstOrDefaultAsync(cancellationToken));
    public async Task<IReadOnlyList<Quote>> ListByQuoteRequestAsync(string quoteRequestId, CancellationToken cancellationToken) => (await Collection.Find(document => document.QuoteRequestId == quoteRequestId).SortByDescending(document => document.CreatedUtc).ToListAsync(cancellationToken)).Select(Map).ToList();
    public async Task<IReadOnlyList<Quote>> ListActiveForProviderAsync(string providerId, CancellationToken cancellationToken) => (await Collection.Find(document => document.ProviderId == providerId && document.Status == QuoteStatus.Submitted).SortBy(document => document.ExpiresAtUtc).ToListAsync(cancellationToken)).Select(Map).ToList();
    public Task SaveAsync(Quote quote, CancellationToken cancellationToken) => Collection.ReplaceOneAsync(document => document.Id == quote.Id, Map(quote), new ReplaceOptions { IsUpsert = true }, cancellationToken);
    private static Quote? MapOrDefault(QuoteDocument? document) => document is null ? null : Map(document);
    private static Quote Map(QuoteDocument document) { var result = Quote.Create(document.Id, document.QuoteRequestId, document.ProviderId, document.CustomerId, Map(document.QuotedAmount), Map(document.ProposedServiceWindow), EnsureUtc(document.ExpiresAtUtc), EnsureUtc(document.CreatedUtc)); var quote = result.Value!; if (document.Status == QuoteStatus.Accepted && document.AcceptedUtc.HasValue) quote.Accept(EnsureUtc(document.AcceptedUtc.Value)); if (document.Status == QuoteStatus.Declined) quote.Decline(EnsureUtc(document.UpdatedUtc)); return quote; }
    private static QuoteDocument Map(Quote quote) => new() { Id = quote.Id, QuoteRequestId = quote.QuoteRequestId, ProviderId = quote.ProviderId, CustomerId = quote.CustomerId, QuotedAmount = Map(quote.QuotedAmount), ProposedServiceWindow = Map(quote.ProposedServiceWindow), Status = quote.Status, ExpiresAtUtc = EnsureUtc(quote.ExpiresAtUtc), CreatedUtc = EnsureUtc(quote.CreatedUtc), UpdatedUtc = EnsureUtc(quote.UpdatedUtc), AcceptedUtc = quote.AcceptedUtc };
    private static Money Map(MoneyDocument money) => new(money.Amount, money.Currency);
    private static MoneyDocument Map(Money money) => new() { Amount = money.Amount, Currency = money.Currency };
    private static UtcDateTimeRange Map(UtcDateTimeRangeDocument range) => new(EnsureUtc(range.StartsAtUtc), EnsureUtc(range.EndsAtUtc));
    private static UtcDateTimeRangeDocument Map(UtcDateTimeRange range) => new() { StartsAtUtc = EnsureUtc(range.StartsAtUtc), EndsAtUtc = EnsureUtc(range.EndsAtUtc) };
    private static DateTime EnsureUtc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}

public sealed class MongoBookingRepository(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : IBookingRepository
{
    private IMongoCollection<BookingDocument> Collection => database.GetCollection<BookingDocument>(MarketplaceMongoSchema.Bookings(mongoOptions.Value.CollectionPrefix));
    public async Task<Booking?> GetByIdAsync(string bookingId, CancellationToken cancellationToken) => MapOrDefault(await Collection.Find(document => document.Id == bookingId).FirstOrDefaultAsync(cancellationToken));
    public Task<IReadOnlyList<Booking>> ListForProviderAsync(BookingScheduleQuery query, CancellationToken cancellationToken) => FindByPartyAsync(query, query.PartyId, nameof(BookingDocument.ProviderId), cancellationToken);
    public Task<IReadOnlyList<Booking>> ListForCustomerAsync(BookingScheduleQuery query, CancellationToken cancellationToken) => FindByPartyAsync(query, query.PartyId, nameof(BookingDocument.CustomerId), cancellationToken);
    public Task SaveAsync(Booking booking, CancellationToken cancellationToken) => Collection.ReplaceOneAsync(document => document.Id == booking.Id, Map(booking), new ReplaceOptions { IsUpsert = true }, cancellationToken);
    private async Task<IReadOnlyList<Booking>> FindByPartyAsync(BookingScheduleQuery query, string partyId, string fieldName, CancellationToken cancellationToken)
    {
        var builder = Builders<BookingDocument>.Filter;
        var filter = builder.Eq(fieldName, partyId);
        if (query.Statuses.Count > 0) filter &= builder.In(document => document.Status, query.Statuses);
        if (query.WindowStartUtc.HasValue) filter &= builder.Gte("ScheduledWindow.StartsAtUtc", EnsureUtc(query.WindowStartUtc.Value));
        if (query.WindowEndUtc.HasValue) filter &= builder.Lte("ScheduledWindow.EndsAtUtc", EnsureUtc(query.WindowEndUtc.Value));
        var documents = await Collection.Find(filter).SortBy(document => document.ScheduledWindow.StartsAtUtc).ToListAsync(cancellationToken);
        return documents.Select(Map).ToList();
    }
    private static Booking? MapOrDefault(BookingDocument? document) => document is null ? null : Map(document);
    private static Booking Map(BookingDocument document) { var result = Booking.Create(document.Id, document.QuoteId, document.QuoteRequestId, document.CustomerId, document.ProviderId, Map(document.ScheduledWindow), document.IdempotencyKey, EnsureUtc(document.CreatedUtc)); var booking = result.Value!; foreach (var history in document.History.Skip(1)) { switch (history.Status) { case BookingStatus.Confirmed: booking.Confirm(EnsureUtc(history.ChangedUtc), history.ChangedByUserId); break; case BookingStatus.InProgress: booking.Start(EnsureUtc(history.ChangedUtc), history.ChangedByUserId); break; case BookingStatus.Completed: booking.Complete(EnsureUtc(history.ChangedUtc), history.ChangedByUserId); break; case BookingStatus.Cancelled: booking.Cancel(EnsureUtc(history.ChangedUtc), history.ChangedByUserId, history.Reason); break; } } return booking; }
    private static BookingDocument Map(Booking booking) => new() { Id = booking.Id, QuoteId = booking.QuoteId, QuoteRequestId = booking.QuoteRequestId, CustomerId = booking.CustomerId, ProviderId = booking.ProviderId, ScheduledWindow = Map(booking.ScheduledWindow), Status = booking.Status, History = booking.History.Select(Map).ToList(), CreatedUtc = EnsureUtc(booking.CreatedUtc), UpdatedUtc = EnsureUtc(booking.UpdatedUtc), IdempotencyKey = booking.IdempotencyKey };
    private static BookingStatusHistoryDocument Map(BookingStatusHistory history) => new() { Status = history.Status, ChangedByUserId = history.ChangedByUserId, Reason = history.Reason, ChangedUtc = EnsureUtc(history.ChangedUtc) };
    private static UtcDateTimeRange Map(UtcDateTimeRangeDocument range) => new(EnsureUtc(range.StartsAtUtc), EnsureUtc(range.EndsAtUtc));
    private static UtcDateTimeRangeDocument Map(UtcDateTimeRange range) => new() { StartsAtUtc = EnsureUtc(range.StartsAtUtc), EndsAtUtc = EnsureUtc(range.EndsAtUtc) };
    private static DateTime EnsureUtc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}

public sealed class MongoReviewRepository(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : IReviewRepository
{
    private IMongoCollection<ReviewDocument> Collection => database.GetCollection<ReviewDocument>(MarketplaceMongoSchema.Reviews(mongoOptions.Value.CollectionPrefix));
    public async Task<Review?> GetByBookingIdAsync(string bookingId, CancellationToken cancellationToken) => MapOrDefault(await Collection.Find(document => document.BookingId == bookingId).FirstOrDefaultAsync(cancellationToken));
    public async Task<IReadOnlyList<Review>> ListPublishedForProviderAsync(string providerId, int take, CancellationToken cancellationToken) => (await Collection.Find(document => document.ProviderId == providerId && document.Status == ReviewStatus.Published).SortByDescending(document => document.PublishedUtc).Limit(Math.Max(1, take)).ToListAsync(cancellationToken)).Select(Map).ToList();
    public Task SaveAsync(Review review, CancellationToken cancellationToken) => Collection.ReplaceOneAsync(document => document.Id == review.Id, Map(review), new ReplaceOptions { IsUpsert = true }, cancellationToken);
    private static Review? MapOrDefault(ReviewDocument? document) => document is null ? null : Map(document);
    private static Review Map(ReviewDocument document) { var result = Review.Create(document.Id, document.BookingId, document.CustomerId, document.ProviderId, document.Rating, document.Comment, EnsureUtc(document.CreatedUtc)); var review = result.Value!; if (document.Status == ReviewStatus.Published && document.PublishedUtc.HasValue) review.Publish(EnsureUtc(document.PublishedUtc.Value)); if (document.Status == ReviewStatus.Hidden) review.Hide(EnsureUtc(document.PublishedUtc ?? document.CreatedUtc)); return review; }
    private static ReviewDocument Map(Review review) => new() { Id = review.Id, BookingId = review.BookingId, CustomerId = review.CustomerId, ProviderId = review.ProviderId, Rating = review.Rating, Comment = review.Comment, Status = review.Status, CreatedUtc = EnsureUtc(review.CreatedUtc), PublishedUtc = review.PublishedUtc };
    private static DateTime EnsureUtc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}

public sealed class MongoRatingSummaryRepository(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : IRatingSummaryRepository
{
    private IMongoCollection<RatingSummaryDocument> Collection => database.GetCollection<RatingSummaryDocument>(MarketplaceMongoSchema.RatingSummaries(mongoOptions.Value.CollectionPrefix));
    public async Task<RatingSummary?> GetByProviderIdAsync(string providerId, CancellationToken cancellationToken) => MapOrDefault(await Collection.Find(document => document.ProviderId == providerId).FirstOrDefaultAsync(cancellationToken));
    public Task SaveAsync(RatingSummary summary, CancellationToken cancellationToken) => Collection.ReplaceOneAsync(document => document.ProviderId == summary.ProviderId, Map(summary), new ReplaceOptions { IsUpsert = true }, cancellationToken);
    private static RatingSummary? MapOrDefault(RatingSummaryDocument? document) { if (document is null) return null; var summary = RatingSummary.Empty(document.ProviderId, EnsureUtc(document.UpdatedUtc)); foreach (var pair in document.RatingCounts.OrderBy(pair => pair.Key)) { for (var index = 0; index < pair.Value; index++) { summary.ApplyPublishedReview(pair.Key, EnsureUtc(document.UpdatedUtc)); } } return summary; }
    private static RatingSummaryDocument Map(RatingSummary summary) => new() { ProviderId = summary.ProviderId, AverageRating = summary.AverageRating, TotalReviews = summary.TotalReviews, RatingCounts = summary.RatingCounts.ToDictionary(), UpdatedUtc = EnsureUtc(summary.UpdatedUtc) };
    private static DateTime EnsureUtc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}
