using ServiceMarketplace.Reputation.Domain;
using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.Reputation.Application.Abstractions;

public sealed record BookingReviewEligibility(
    string BookingId,
    string ProviderId,
    string CustomerId,
    bool CanSubmitReview);

public interface IReviewRepository
{
    Task<Review?> GetByBookingIdAsync(string bookingId, CancellationToken cancellationToken);
    Task<Review?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken);
    Task<IReadOnlyList<Review>> ListActiveForProviderAsync(string providerId, int take, CancellationToken cancellationToken);
    Task SaveAsync(Review review, CancellationToken cancellationToken);
}

public interface IProviderReputationSummaryRepository
{
    Task<ProviderReputationSummary?> GetByProviderIdAsync(string providerId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ProviderReputationSummary>> ListByProviderIdsAsync(IEnumerable<string> providerIds, CancellationToken cancellationToken);
    Task SaveAsync(ProviderReputationSummary summary, CancellationToken cancellationToken);
}

public interface IBookingReviewEligibilityGateway
{
    Task<Result<BookingReviewEligibility>> ValidateCustomerReviewEligibilityAsync(string bookingId, string accessToken, CancellationToken cancellationToken);
}
