namespace ServiceMarketplace.Contracts.Reputation;

public sealed record CreateReviewRequest(
    int Rating,
    string Comment,
    string? IdempotencyKey);

public sealed record ReviewResponse(
    string Id,
    string BookingId,
    string ProviderId,
    string CustomerId,
    int Rating,
    string Comment,
    string Status,
    DateTime SubmittedAtUtc,
    DateTime? ModeratedAtUtc);

public sealed record CustomerBookingReviewContextResponse(
    string BookingId,
    string ProviderId,
    string CustomerId,
    bool CanSubmitReview,
    ReviewResponse? Review);

public sealed record ProviderReputationSummaryResponse(
    string ProviderId,
    decimal? AverageRating,
    int TotalReviews,
    IReadOnlyDictionary<int, int> RatingDistribution,
    DateTime? LastUpdatedUtc);

public sealed record QueryProviderReputationSummariesRequest(
    string[] ProviderIds);

public sealed record FilterProvidersByMinimumRatingRequest(
    string[] ProviderIds,
    decimal MinimumRating);

public sealed record FilteredProviderSetResponse(
    string[] ProviderIds,
    int TotalProviders);

public sealed record ProviderPublicReviewResponse(
    string Id,
    string ProviderId,
    int Rating,
    string Comment,
    DateTime SubmittedAtUtc);
