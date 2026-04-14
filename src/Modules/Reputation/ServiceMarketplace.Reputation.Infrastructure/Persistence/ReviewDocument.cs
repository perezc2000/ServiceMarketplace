using MongoDB.Bson.Serialization.Attributes;
using ServiceMarketplace.Reputation.Domain;

namespace ServiceMarketplace.Reputation.Infrastructure.Persistence;

public sealed class ReviewDocument
{
    [BsonId] public string Id { get; set; } = string.Empty;
    public string BookingId { get; set; } = string.Empty;
    public string ProviderId { get; set; } = string.Empty;
    public string CustomerId { get; set; } = string.Empty;
    public int Rating { get; set; }
    public string Comment { get; set; } = string.Empty;
    public ReviewStatus Status { get; set; }
    public string? IdempotencyKey { get; set; }
    public DateTime SubmittedAtUtc { get; set; }
    public DateTime? ModeratedAtUtc { get; set; }
}
