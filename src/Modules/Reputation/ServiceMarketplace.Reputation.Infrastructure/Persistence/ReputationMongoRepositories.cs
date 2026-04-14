using Microsoft.Extensions.Options;
using MongoDB.Driver;
using ServiceMarketplace.Reputation.Application.Abstractions;
using ServiceMarketplace.Reputation.Domain;
using ServiceMarketplace.SharedKernel.Configuration;

namespace ServiceMarketplace.Reputation.Infrastructure.Persistence;

public sealed class MongoReviewRepository(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : IReviewRepository
{
    private IMongoCollection<ReviewDocument> Collection => database.GetCollection<ReviewDocument>(ReputationMongoSchema.Reviews(mongoOptions.Value.CollectionPrefix));

    public async Task<Review?> GetByBookingIdAsync(string bookingId, CancellationToken cancellationToken)
        => MapOrDefault(await Collection.Find(document => document.BookingId == bookingId).FirstOrDefaultAsync(cancellationToken));

    public async Task<Review?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken)
        => MapOrDefault(await Collection.Find(document => document.IdempotencyKey == idempotencyKey).FirstOrDefaultAsync(cancellationToken));

    public async Task<IReadOnlyList<Review>> ListActiveForProviderAsync(string providerId, int take, CancellationToken cancellationToken)
        => (await Collection.Find(document => document.ProviderId == providerId && document.Status == ReviewStatus.Active)
            .SortByDescending(document => document.SubmittedAtUtc)
            .Limit(Math.Max(1, take))
            .ToListAsync(cancellationToken)).Select(Map).ToList();

    public Task SaveAsync(Review review, CancellationToken cancellationToken)
        => Collection.ReplaceOneAsync(document => document.Id == review.Id, Map(review), new ReplaceOptions { IsUpsert = true }, cancellationToken);

    private static Review? MapOrDefault(ReviewDocument? document) => document is null ? null : Map(document);

    private static Review Map(ReviewDocument document)
    {
        var result = Review.Create(document.Id, document.BookingId, document.ProviderId, document.CustomerId, document.Rating, document.Comment, document.IdempotencyKey, EnsureUtc(document.SubmittedAtUtc));
        var review = result.Value!;
        if (document.Status == ReviewStatus.Flagged) review.Flag(EnsureUtc(document.ModeratedAtUtc ?? document.SubmittedAtUtc));
        if (document.Status == ReviewStatus.Hidden) review.Hide(EnsureUtc(document.ModeratedAtUtc ?? document.SubmittedAtUtc));
        if (document.Status == ReviewStatus.Removed) review.Remove(EnsureUtc(document.ModeratedAtUtc ?? document.SubmittedAtUtc));
        return review;
    }

    private static ReviewDocument Map(Review review)
        => new()
        {
            Id = review.Id,
            BookingId = review.BookingId,
            ProviderId = review.ProviderId,
            CustomerId = review.CustomerId,
            Rating = review.Rating,
            Comment = review.Comment,
            Status = review.Status,
            IdempotencyKey = review.IdempotencyKey,
            SubmittedAtUtc = EnsureUtc(review.SubmittedAtUtc),
            ModeratedAtUtc = review.ModeratedAtUtc
        };

    private static DateTime EnsureUtc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}

public sealed class MongoProviderReputationSummaryRepository(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : IProviderReputationSummaryRepository
{
    private IMongoCollection<ProviderReputationSummaryDocument> Collection => database.GetCollection<ProviderReputationSummaryDocument>(ReputationMongoSchema.Summaries(mongoOptions.Value.CollectionPrefix));

    public async Task<ProviderReputationSummary?> GetByProviderIdAsync(string providerId, CancellationToken cancellationToken)
        => MapOrDefault(await Collection.Find(document => document.ProviderId == providerId).FirstOrDefaultAsync(cancellationToken));

    public async Task<IReadOnlyList<ProviderReputationSummary>> ListByProviderIdsAsync(IEnumerable<string> providerIds, CancellationToken cancellationToken)
    {
        var ids = providerIds.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (ids.Length == 0)
        {
            return Array.Empty<ProviderReputationSummary>();
        }

        return (await Collection.Find(document => ids.Contains(document.ProviderId)).ToListAsync(cancellationToken))
            .Select(Map)
            .ToArray();
    }

    public Task SaveAsync(ProviderReputationSummary summary, CancellationToken cancellationToken)
        => Collection.ReplaceOneAsync(document => document.ProviderId == summary.ProviderId, Map(summary), new ReplaceOptions { IsUpsert = true }, cancellationToken);

    private static ProviderReputationSummary? MapOrDefault(ProviderReputationSummaryDocument? document)
        => document is null ? null : Map(document);

    private static ProviderReputationSummary Map(ProviderReputationSummaryDocument document)
        => ProviderReputationSummary.Rehydrate(document.ProviderId, document.RatingDistribution, document.LastUpdatedUtc);

    private static ProviderReputationSummaryDocument Map(ProviderReputationSummary summary)
        => new()
        {
            ProviderId = summary.ProviderId,
            AverageRating = summary.AverageRating,
            TotalReviews = summary.TotalReviews,
            RatingDistribution = summary.RatingDistribution.ToDictionary(),
            LastUpdatedUtc = summary.LastUpdatedUtc
        };
}
