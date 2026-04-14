using ServiceMarketplace.Contracts.Reputation;
using ServiceMarketplace.Reputation.Application.Abstractions;
using ServiceMarketplace.Reputation.Domain;
using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.Reputation.Application.UseCases;

public sealed record GetCustomerBookingReviewContextQuery(string BookingId, string AccessToken);
public sealed record SubmitCustomerBookingReviewCommand(string BookingId, string AccessToken, CreateReviewRequest Request);
public sealed record GetProviderReputationSummaryQuery(string ProviderId);
public sealed record QueryProviderReputationSummariesCommand(IReadOnlyCollection<string> ProviderIds);
public sealed record FilterProvidersByMinimumRatingCommand(IReadOnlyCollection<string> ProviderIds, decimal MinimumRating);
public sealed record ListProviderPublicReviewsQuery(string ProviderId, int Take);

public sealed class GetCustomerBookingReviewContextHandler(
    IBookingReviewEligibilityGateway bookingGateway,
    IReviewRepository reviewRepository)
{
    public async Task<Result<CustomerBookingReviewContextResponse>> HandleAsync(GetCustomerBookingReviewContextQuery query, CancellationToken cancellationToken)
    {
        var eligibility = await bookingGateway.ValidateCustomerReviewEligibilityAsync(query.BookingId, query.AccessToken, cancellationToken);
        if (eligibility.IsFailure)
        {
            return Result<CustomerBookingReviewContextResponse>.Failure(eligibility.Error!);
        }

        var bookingEligibility = eligibility.Value!;
        var review = await reviewRepository.GetByBookingIdAsync(query.BookingId, cancellationToken);
        return Result<CustomerBookingReviewContextResponse>.Success(new CustomerBookingReviewContextResponse(
            query.BookingId,
            bookingEligibility.ProviderId,
            bookingEligibility.CustomerId,
            bookingEligibility.CanSubmitReview && review is null,
            review is null ? null : ReputationHandlerSupport.MapReview(review)));
    }
}

public sealed class SubmitCustomerBookingReviewHandler(
    IBookingReviewEligibilityGateway bookingGateway,
    IReviewRepository reviewRepository,
    IProviderReputationSummaryRepository summaryRepository,
    TimeProvider timeProvider)
{
    public async Task<Result<CustomerBookingReviewContextResponse>> HandleAsync(SubmitCustomerBookingReviewCommand command, CancellationToken cancellationToken)
    {
        var eligibility = await bookingGateway.ValidateCustomerReviewEligibilityAsync(command.BookingId, command.AccessToken, cancellationToken);
        if (eligibility.IsFailure)
        {
            return Result<CustomerBookingReviewContextResponse>.Failure(eligibility.Error!);
        }

        var bookingEligibility = eligibility.Value!;
        var idempotencyKey = ReputationHandlerSupport.NormalizeIdempotencyKey(command.Request.IdempotencyKey, command.BookingId);
        var existingByBooking = await reviewRepository.GetByBookingIdAsync(command.BookingId, cancellationToken);
        if (existingByBooking is not null)
        {
            return Result<CustomerBookingReviewContextResponse>.Success(new CustomerBookingReviewContextResponse(
                command.BookingId,
                bookingEligibility.ProviderId,
                bookingEligibility.CustomerId,
                false,
                ReputationHandlerSupport.MapReview(existingByBooking)));
        }

        var existingByKey = await reviewRepository.GetByIdempotencyKeyAsync(idempotencyKey, cancellationToken);
        if (existingByKey is not null)
        {
            if (!string.Equals(existingByKey.BookingId, command.BookingId, StringComparison.OrdinalIgnoreCase))
            {
                return Result<CustomerBookingReviewContextResponse>.Failure(new Error("reputation.review.idempotency_conflict", "The supplied review idempotency key is already associated with a different booking."));
            }

            return Result<CustomerBookingReviewContextResponse>.Success(new CustomerBookingReviewContextResponse(
                command.BookingId,
                existingByKey.ProviderId,
                existingByKey.CustomerId,
                false,
                ReputationHandlerSupport.MapReview(existingByKey)));
        }

        if (!bookingEligibility.CanSubmitReview)
        {
            return Result<CustomerBookingReviewContextResponse>.Failure(new Error("reputation.review.ineligible", "This booking is not currently eligible for review."));
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var reviewResult = Review.Create(
            Guid.NewGuid().ToString("N"),
            command.BookingId,
            bookingEligibility.ProviderId,
            bookingEligibility.CustomerId,
            command.Request.Rating,
            command.Request.Comment,
            idempotencyKey,
            utcNow);

        if (reviewResult.IsFailure)
        {
            return Result<CustomerBookingReviewContextResponse>.Failure(reviewResult.Error!);
        }

        var review = reviewResult.Value!;
        await reviewRepository.SaveAsync(review, cancellationToken);

        var summary = await summaryRepository.GetByProviderIdAsync(bookingEligibility.ProviderId, cancellationToken)
            ?? ProviderReputationSummary.Empty(bookingEligibility.ProviderId);
        var applyResult = summary.ApplyActiveReview(review.Rating, utcNow);
        if (applyResult.IsFailure)
        {
            return Result<CustomerBookingReviewContextResponse>.Failure(applyResult.Error!);
        }

        await summaryRepository.SaveAsync(summary, cancellationToken);
        return Result<CustomerBookingReviewContextResponse>.Success(new CustomerBookingReviewContextResponse(
            command.BookingId,
            bookingEligibility.ProviderId,
            bookingEligibility.CustomerId,
            false,
            ReputationHandlerSupport.MapReview(review)));
    }
}

public sealed class GetProviderReputationSummaryHandler(IProviderReputationSummaryRepository summaryRepository)
{
    public async Task<Result<ProviderReputationSummaryResponse>> HandleAsync(GetProviderReputationSummaryQuery query, CancellationToken cancellationToken)
    {
        var summary = await summaryRepository.GetByProviderIdAsync(query.ProviderId, cancellationToken)
            ?? ProviderReputationSummary.Empty(query.ProviderId);
        return Result<ProviderReputationSummaryResponse>.Success(ReputationHandlerSupport.MapSummary(summary));
    }
}

public sealed class QueryProviderReputationSummariesHandler(IProviderReputationSummaryRepository summaryRepository)
{
    public async Task<Result<IReadOnlyList<ProviderReputationSummaryResponse>>> HandleAsync(QueryProviderReputationSummariesCommand command, CancellationToken cancellationToken)
    {
        var providerIds = command.ProviderIds.Where(id => !string.IsNullOrWhiteSpace(id)).Select(id => id.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (providerIds.Length == 0)
        {
            return Result<IReadOnlyList<ProviderReputationSummaryResponse>>.Success(Array.Empty<ProviderReputationSummaryResponse>());
        }

        var summaries = await summaryRepository.ListByProviderIdsAsync(providerIds, cancellationToken);
        var lookup = summaries.ToDictionary(item => item.ProviderId, StringComparer.OrdinalIgnoreCase);
        return Result<IReadOnlyList<ProviderReputationSummaryResponse>>.Success(providerIds.Select(providerId =>
        {
            var summary = lookup.GetValueOrDefault(providerId) ?? ProviderReputationSummary.Empty(providerId);
            return ReputationHandlerSupport.MapSummary(summary);
        }).ToArray());
    }
}

public sealed class FilterProvidersByMinimumRatingHandler(IProviderReputationSummaryRepository summaryRepository)
{
    public async Task<Result<FilteredProviderSetResponse>> HandleAsync(FilterProvidersByMinimumRatingCommand command, CancellationToken cancellationToken)
    {
        if (command.MinimumRating is < 0m or > 5m)
        {
            return Result<FilteredProviderSetResponse>.Failure(new Error("reputation.summary.minimum_rating_invalid", "Minimum rating filters must be between 0 and 5."));
        }

        var providerIds = command.ProviderIds
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Select(id => id.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (providerIds.Length == 0)
        {
            return Result<FilteredProviderSetResponse>.Success(new FilteredProviderSetResponse([], 0));
        }

        var summaries = await summaryRepository.ListByProviderIdsAsync(providerIds, cancellationToken);
        var lookup = summaries.ToDictionary(item => item.ProviderId, StringComparer.OrdinalIgnoreCase);
        var filtered = providerIds
            .Where(providerId => lookup.TryGetValue(providerId, out var summary)
                && summary.AverageRating.HasValue
                && summary.AverageRating.Value >= command.MinimumRating)
            .ToArray();

        return Result<FilteredProviderSetResponse>.Success(new FilteredProviderSetResponse(filtered, filtered.Length));
    }
}

public sealed class ListProviderPublicReviewsHandler(IReviewRepository reviewRepository)
{
    public async Task<Result<IReadOnlyList<ProviderPublicReviewResponse>>> HandleAsync(ListProviderPublicReviewsQuery query, CancellationToken cancellationToken)
        => Result<IReadOnlyList<ProviderPublicReviewResponse>>.Success(
            (await reviewRepository.ListActiveForProviderAsync(query.ProviderId, Math.Max(1, query.Take), cancellationToken))
            .Select(review => new ProviderPublicReviewResponse(review.Id, review.ProviderId, review.Rating, review.Comment, review.SubmittedAtUtc))
            .ToArray());
}

internal static class ReputationHandlerSupport
{
    internal static string NormalizeIdempotencyKey(string? idempotencyKey, string bookingId)
        => string.IsNullOrWhiteSpace(idempotencyKey) ? $"review:{bookingId}" : idempotencyKey.Trim();

    internal static ReviewResponse MapReview(Review review)
        => new(
            review.Id,
            review.BookingId,
            review.ProviderId,
            review.CustomerId,
            review.Rating,
            review.Comment,
            review.Status.ToString(),
            review.SubmittedAtUtc,
            review.ModeratedAtUtc);

    internal static ProviderReputationSummaryResponse MapSummary(ProviderReputationSummary summary)
        => new(
            summary.ProviderId,
            summary.AverageRating,
            summary.TotalReviews,
            new Dictionary<int, int>(summary.RatingDistribution),
            summary.LastUpdatedUtc);
}
