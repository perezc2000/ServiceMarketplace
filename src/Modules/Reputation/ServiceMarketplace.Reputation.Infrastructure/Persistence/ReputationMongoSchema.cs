using MongoDB.Bson;
using MongoDB.Driver;
using ServiceMarketplace.SharedKernel.Diagnostics;

namespace ServiceMarketplace.Reputation.Infrastructure.Persistence;

public static class ReputationMongoSchema
{
    public static string Reviews(string prefix) => $"{prefix}_reviews";
    public static string Summaries(string prefix) => $"{prefix}_summaries";
    public static string BootstrapState(string prefix) => $"{prefix}_bootstrap_state";

    public static IReadOnlyCollection<CreateIndexModel<ReviewDocument>> BuildReviewIndexes() =>
    [
        new CreateIndexModel<ReviewDocument>(Builders<ReviewDocument>.IndexKeys.Ascending(document => document.BookingId), new CreateIndexOptions { Unique = true, Name = "ux_reputation_reviews_booking_id" }),
        new CreateIndexModel<ReviewDocument>(Builders<ReviewDocument>.IndexKeys.Ascending(document => document.IdempotencyKey), new CreateIndexOptions<ReviewDocument> { Unique = true, Name = "ux_reputation_reviews_idempotency_key", PartialFilterExpression = new BsonDocument("IdempotencyKey", new BsonDocument("$type", "string")) }),
        new CreateIndexModel<ReviewDocument>(Builders<ReviewDocument>.IndexKeys.Ascending(document => document.ProviderId).Ascending(document => document.Status).Descending(document => document.SubmittedAtUtc), new CreateIndexOptions { Name = "ix_reputation_reviews_provider_status_submitted_utc" }),
        new CreateIndexModel<ReviewDocument>(Builders<ReviewDocument>.IndexKeys.Ascending(document => document.CustomerId).Descending(document => document.SubmittedAtUtc), new CreateIndexOptions { Name = "ix_reputation_reviews_customer_submitted_utc" })
    ];

    public static IReadOnlyCollection<CreateIndexModel<ProviderReputationSummaryDocument>> BuildSummaryIndexes() => [];

    public static CreateIndexModel<ModuleBootstrapStateDocument> BuildBootstrapStateIndex(string prefix) =>
        new(Builders<ModuleBootstrapStateDocument>.IndexKeys.Ascending(document => document.ModuleName), new CreateIndexOptions { Unique = true, Name = $"ux_{prefix}_bootstrap_state_module_name" });
}
