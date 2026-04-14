using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using ServiceMarketplace.SharedKernel.Configuration;
using ServiceMarketplace.SharedKernel.Diagnostics;
using ServiceMarketplace.SharedKernel.Startup;

namespace ServiceMarketplace.Marketplace.Infrastructure.Persistence;

public sealed class MarketplaceMongoIndexRegistration(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : IMongoIndexRegistration
{
    public async Task ApplyAsync(CancellationToken cancellationToken)
    {
        var prefix = mongoOptions.Value.CollectionPrefix;
        var bootstrapCollection = database.GetCollection<ModuleBootstrapStateDocument>(MarketplaceMongoSchema.BootstrapState(prefix));
        await bootstrapCollection.Indexes.CreateOneAsync(MarketplaceMongoSchema.BuildBootstrapStateIndex(prefix), cancellationToken: cancellationToken);
        await CreateIndexesAsync(database.GetCollection<ServiceCategoryDocument>(MarketplaceMongoSchema.ServiceCategories(prefix)), MarketplaceMongoSchema.BuildServiceCategoryIndexes(), cancellationToken);
        await CreateIndexesAsync(database.GetCollection<ServiceOfferingDocument>(MarketplaceMongoSchema.ServiceOfferings(prefix)), MarketplaceMongoSchema.BuildServiceOfferingIndexes(), cancellationToken);
        await CreateIndexesAsync(database.GetCollection<ServiceOfferingSearchDocumentMongo>(MarketplaceMongoSchema.ServiceOfferingSearchDocuments(prefix)), MarketplaceMongoSchema.BuildServiceOfferingSearchIndexes(), cancellationToken);
        await CreateIndexesAsync(database.GetCollection<QuoteRequestDocument>(MarketplaceMongoSchema.QuoteRequests(prefix)), MarketplaceMongoSchema.BuildQuoteRequestIndexes(), cancellationToken);
        await CreateIndexesAsync(database.GetCollection<QuoteDocument>(MarketplaceMongoSchema.Quotes(prefix)), MarketplaceMongoSchema.BuildQuoteIndexes(), cancellationToken);
        await CreateIndexesAsync(database.GetCollection<QuoteAcceptanceDocument>(MarketplaceMongoSchema.QuoteAcceptances(prefix)), MarketplaceMongoSchema.BuildQuoteAcceptanceIndexes(), cancellationToken);
        await bootstrapCollection.ReplaceOneAsync(document => document.ModuleName == "Marketplace", new ModuleBootstrapStateDocument { Id = "Marketplace-bootstrap-state", ModuleName = "Marketplace", BootstrappedUtc = DateTime.UtcNow }, new ReplaceOptions { IsUpsert = true }, cancellationToken);
    }

    private static Task CreateIndexesAsync<TDocument>(
        IMongoCollection<TDocument> collection,
        IReadOnlyCollection<CreateIndexModel<TDocument>> indexes,
        CancellationToken cancellationToken)
    {
        return indexes.Count == 0
            ? Task.CompletedTask
            : CreateMissingIndexesAsync(collection, indexes, cancellationToken);
    }

    private static async Task CreateMissingIndexesAsync<TDocument>(
        IMongoCollection<TDocument> collection,
        IReadOnlyCollection<CreateIndexModel<TDocument>> indexes,
        CancellationToken cancellationToken)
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

}

public sealed class MarketplaceMongoHealthCheck(IMongoDatabase database) : IHealthCheck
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
