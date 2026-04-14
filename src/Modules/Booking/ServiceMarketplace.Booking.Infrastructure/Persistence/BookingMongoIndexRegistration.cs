using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using ServiceMarketplace.SharedKernel.Configuration;
using ServiceMarketplace.SharedKernel.Diagnostics;
using ServiceMarketplace.SharedKernel.Startup;

namespace ServiceMarketplace.Booking.Infrastructure.Persistence;

public sealed class BookingMongoIndexRegistration(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : IMongoIndexRegistration
{
    public async Task ApplyAsync(CancellationToken cancellationToken)
    {
        var prefix = mongoOptions.Value.CollectionPrefix;
        var bootstrapCollection = database.GetCollection<ModuleBootstrapStateDocument>(BookingMongoSchema.BootstrapState(prefix));
        var bookingCollection = database.GetCollection<BookingDocument>(BookingMongoSchema.Bookings(prefix));
        await bootstrapCollection.Indexes.CreateOneAsync(BookingMongoSchema.BuildBootstrapStateIndex(prefix), cancellationToken: cancellationToken);
        await DropIndexIfExistsAsync(bookingCollection, "ux_marketplace_bookings_quote_id", cancellationToken);
        await DropIndexIfExistsAsync(bookingCollection, "ux_marketplace_bookings_idempotency_key", cancellationToken);
        await DropIndexIfExistsAsync(bookingCollection, "ix_marketplace_bookings_provider_status_window_start", cancellationToken);
        await DropIndexIfExistsAsync(bookingCollection, "ix_marketplace_bookings_customer_status_window_start", cancellationToken);
        await DropIndexIfExistsAsync(bookingCollection, "ix_marketplace_bookings_provider_window", cancellationToken);
        await DropIndexIfExistsAsync(bookingCollection, "ix_marketplace_bookings_offering_status", cancellationToken);
        await CreateIndexesAsync(bookingCollection, BookingMongoSchema.BuildBookingIndexes(), cancellationToken);
        await CreateIndexesAsync(database.GetCollection<BookingActionDocument>(BookingMongoSchema.BookingActions(prefix)), BookingMongoSchema.BuildBookingActionIndexes(), cancellationToken);
        await bootstrapCollection.ReplaceOneAsync(document => document.ModuleName == "Booking", new ModuleBootstrapStateDocument { Id = "Booking-bootstrap-state", ModuleName = "Booking", BootstrappedUtc = DateTime.UtcNow }, new ReplaceOptions { IsUpsert = true }, cancellationToken);
    }

    private static Task CreateIndexesAsync<TDocument>(IMongoCollection<TDocument> collection, IReadOnlyCollection<CreateIndexModel<TDocument>> indexes, CancellationToken cancellationToken)
        => indexes.Count == 0 ? Task.CompletedTask : CreateMissingIndexesAsync(collection, indexes, cancellationToken);

    private static async Task CreateMissingIndexesAsync<TDocument>(IMongoCollection<TDocument> collection, IReadOnlyCollection<CreateIndexModel<TDocument>> indexes, CancellationToken cancellationToken)
    {
        var existingCursor = await collection.Indexes.ListAsync(cancellationToken);
        var existingIndexes = await existingCursor.ToListAsync(cancellationToken);
        var existingNames = existingIndexes
            .Where(document => document.TryGetValue("name", out var name) && name.IsString)
            .Select(document => document["name"].AsString)
            .ToHashSet(StringComparer.Ordinal);

        var missingIndexes = indexes
            .Where(index => !string.IsNullOrWhiteSpace(index.Options?.Name) && !existingNames.Contains(index.Options!.Name))
            .ToArray();

        if (missingIndexes.Length > 0)
        {
            await collection.Indexes.CreateManyAsync(missingIndexes, cancellationToken);
        }
    }

    private static async Task DropIndexIfExistsAsync<TDocument>(IMongoCollection<TDocument> collection, string indexName, CancellationToken cancellationToken)
    {
        var indexes = await collection.Indexes.ListAsync(cancellationToken);
        var documents = await indexes.ToListAsync(cancellationToken);
        if (documents.Any(document => document.TryGetValue("name", out var name) && name.IsString && string.Equals(name.AsString, indexName, StringComparison.Ordinal)))
        {
            await collection.Indexes.DropOneAsync(indexName, cancellationToken);
        }
    }
}

public sealed class BookingMongoHealthCheck(IMongoDatabase database) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            await database.RunCommandAsync<BsonDocument>(new BsonDocument("ping", 1), cancellationToken: cancellationToken);
            return HealthCheckResult.Healthy("MongoDB connection is available.");
        }
        catch (Exception exception)
        {
            return HealthCheckResult.Unhealthy("MongoDB connection failed.", exception);
        }
    }
}
