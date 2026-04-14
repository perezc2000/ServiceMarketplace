using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using ServiceMarketplace.SharedKernel.Configuration;
using ServiceMarketplace.SharedKernel.Diagnostics;
using ServiceMarketplace.SharedKernel.Startup;

namespace ServiceMarketplace.Reputation.Infrastructure.Persistence;

public sealed class ReputationMongoIndexRegistration(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : IMongoIndexRegistration
{
    public async Task ApplyAsync(CancellationToken cancellationToken)
    {
        var prefix = mongoOptions.Value.CollectionPrefix;
        var bootstrapCollection = database.GetCollection<ModuleBootstrapStateDocument>(ReputationMongoSchema.BootstrapState(prefix));

        await bootstrapCollection.Indexes.CreateOneAsync(ReputationMongoSchema.BuildBootstrapStateIndex(prefix), cancellationToken: cancellationToken);
        await CreateIndexesAsync(database.GetCollection<ReviewDocument>(ReputationMongoSchema.Reviews(prefix)), ReputationMongoSchema.BuildReviewIndexes(), cancellationToken);
        await CreateIndexesAsync(database.GetCollection<ProviderReputationSummaryDocument>(ReputationMongoSchema.Summaries(prefix)), ReputationMongoSchema.BuildSummaryIndexes(), cancellationToken);
        await bootstrapCollection.ReplaceOneAsync(
            document => document.ModuleName == "Reputation",
            new ModuleBootstrapStateDocument { Id = "Reputation-bootstrap-state", ModuleName = "Reputation", BootstrappedUtc = DateTime.UtcNow },
            new ReplaceOptions { IsUpsert = true },
            cancellationToken);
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
}

public sealed class ReputationMongoHealthCheck(IMongoDatabase database) : IHealthCheck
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
