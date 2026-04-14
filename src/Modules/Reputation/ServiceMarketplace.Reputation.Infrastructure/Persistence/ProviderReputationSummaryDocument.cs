using MongoDB.Bson.Serialization.Attributes;

namespace ServiceMarketplace.Reputation.Infrastructure.Persistence;

public sealed class ProviderReputationSummaryDocument
{
    [BsonId] public string ProviderId { get; set; } = string.Empty;
    public decimal? AverageRating { get; set; }
    public int TotalReviews { get; set; }
    public Dictionary<int, int> RatingDistribution { get; set; } = [];
    public DateTime? LastUpdatedUtc { get; set; }
}
