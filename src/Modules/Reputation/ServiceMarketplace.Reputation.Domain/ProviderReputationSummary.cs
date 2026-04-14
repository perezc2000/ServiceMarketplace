using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.Reputation.Domain;

public sealed class ProviderReputationSummary
{
    private readonly Dictionary<int, int> ratingDistribution;

    private ProviderReputationSummary(string providerId, Dictionary<int, int> ratingDistribution, DateTime? lastUpdatedUtc)
    {
        ProviderId = providerId;
        this.ratingDistribution = ratingDistribution;
        LastUpdatedUtc = lastUpdatedUtc;
    }

    public string ProviderId { get; }
    public decimal? AverageRating => TotalReviews == 0 ? null : decimal.Round(ratingDistribution.Sum(pair => pair.Key * pair.Value) / (decimal)TotalReviews, 2, MidpointRounding.AwayFromZero);
    public int TotalReviews => ratingDistribution.Values.Sum();
    public IReadOnlyDictionary<int, int> RatingDistribution => ratingDistribution;
    public DateTime? LastUpdatedUtc { get; private set; }

    public static ProviderReputationSummary Empty(string providerId)
    {
        if (string.IsNullOrWhiteSpace(providerId))
        {
            throw new ArgumentException("Provider id is required.", nameof(providerId));
        }

        return new ProviderReputationSummary(
            providerId.Trim(),
            new Dictionary<int, int> { [1] = 0, [2] = 0, [3] = 0, [4] = 0, [5] = 0 },
            null);
    }

    public Result ApplyActiveReview(int rating, DateTime updatedUtc)
    {
        if (rating is < 1 or > 5)
        {
            return Result.Failure(new Error("reputation.summary.rating_invalid", "Rating values must be between 1 and 5."));
        }

        if (updatedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("reputation.summary.updated_utc_required", "Summary timestamps must use UTC."));
        }

        ratingDistribution[rating] = ratingDistribution.GetValueOrDefault(rating) + 1;
        LastUpdatedUtc = updatedUtc;
        return Result.Success();
    }

    public static ProviderReputationSummary Rehydrate(string providerId, IReadOnlyDictionary<int, int> ratingDistribution, DateTime? lastUpdatedUtc)
    {
        var normalized = new Dictionary<int, int> { [1] = 0, [2] = 0, [3] = 0, [4] = 0, [5] = 0 };
        foreach (var pair in ratingDistribution)
        {
            if (pair.Key is >= 1 and <= 5)
            {
                normalized[pair.Key] = Math.Max(0, pair.Value);
            }
        }

        return new ProviderReputationSummary(providerId.Trim(), normalized, lastUpdatedUtc);
    }
}
