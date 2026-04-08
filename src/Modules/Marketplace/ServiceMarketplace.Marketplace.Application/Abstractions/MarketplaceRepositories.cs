using ServiceMarketplace.Marketplace.Domain;

namespace ServiceMarketplace.Marketplace.Application.Abstractions;

public sealed record ServiceOfferingSearchCriteria(
    string CategoryId,
    string CoverageZoneCode,
    decimal? MinimumPrice,
    decimal? MaximumPrice,
    IReadOnlyCollection<string> SearchTags);

public sealed record BookingScheduleQuery(
    string PartyId,
    IReadOnlyCollection<BookingStatus> Statuses,
    DateTime? WindowStartUtc,
    DateTime? WindowEndUtc);

public interface IServiceCategoryRepository
{
    Task<ServiceCategory?> GetByIdAsync(string categoryId, CancellationToken cancellationToken);
    Task<ServiceCategory?> GetBySlugAsync(string slug, CancellationToken cancellationToken);
    Task<IReadOnlyList<ServiceCategory>> ListActiveAsync(CancellationToken cancellationToken);
    Task SaveAsync(ServiceCategory category, CancellationToken cancellationToken);
}

public interface IServiceOfferingRepository
{
    Task<ServiceOffering?> GetByIdAsync(string offeringId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ServiceOffering>> SearchAsync(ServiceOfferingSearchCriteria criteria, CancellationToken cancellationToken);
    Task SaveAsync(ServiceOffering offering, CancellationToken cancellationToken);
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
