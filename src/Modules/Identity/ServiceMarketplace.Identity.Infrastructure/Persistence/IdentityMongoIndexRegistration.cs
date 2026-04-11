using Microsoft.Extensions.Diagnostics.HealthChecks;
using MongoDB.Bson;
using MongoDB.Driver;
using ServiceMarketplace.SharedKernel.Diagnostics;
using ServiceMarketplace.SharedKernel.Startup;

namespace ServiceMarketplace.Identity.Infrastructure.Persistence;

public sealed class IdentityMongoIndexRegistration(IdentityMongoContext mongoContext) : IMongoIndexRegistration
{
    public async Task ApplyAsync(CancellationToken cancellationToken)
    {
        var prefix = mongoContext.Options.CollectionPrefix;
        var database = mongoContext.Database;
        var bootstrapCollection = database.GetCollection<ModuleBootstrapStateDocument>(IdentityMongoSchema.BootstrapState(prefix));
        await CreateOneResilientAsync(bootstrapCollection, IdentityMongoSchema.BuildBootstrapStateIndex(prefix), cancellationToken);
        await CreateManyResilientAsync(database.GetCollection<AccessAccountDocument>(IdentityMongoSchema.AccessAccounts(prefix)), IdentityMongoSchema.BuildAccessAccountIndexes(), cancellationToken);
        await CreateManyResilientAsync(database.GetCollection<AccessSessionDocument>(IdentityMongoSchema.AccessSessions(prefix)), IdentityMongoSchema.BuildAccessSessionIndexes(), cancellationToken);

        await bootstrapCollection.ReplaceOneAsync(
            document => document.ModuleName == "Identity",
            new ModuleBootstrapStateDocument { Id = "Identity-bootstrap-state", ModuleName = "Identity", BootstrappedUtc = DateTime.UtcNow },
            new ReplaceOptions { IsUpsert = true },
            cancellationToken);
    }

    private static async Task CreateManyResilientAsync<TDocument>(
        IMongoCollection<TDocument> collection,
        IEnumerable<CreateIndexModel<TDocument>> indexes,
        CancellationToken cancellationToken)
    {
        foreach (var index in indexes)
        {
            await CreateOneResilientAsync(collection, index, cancellationToken);
        }
    }

    private static async Task CreateOneResilientAsync<TDocument>(
        IMongoCollection<TDocument> collection,
        CreateIndexModel<TDocument> index,
        CancellationToken cancellationToken)
    {
        try
        {
            await collection.Indexes.CreateOneAsync(index, cancellationToken: cancellationToken);
        }
        catch (MongoCommandException exception) when (HasNamedIndexShapeConflict(exception) && !string.IsNullOrWhiteSpace(index.Options?.Name))
        {
            await collection.Indexes.DropOneAsync(index.Options!.Name, cancellationToken);
            await collection.Indexes.CreateOneAsync(index, cancellationToken: cancellationToken);
        }
    }

    private static bool HasNamedIndexShapeConflict(MongoCommandException exception)
        => exception.Message.Contains("existing index has the same name as the requested index", StringComparison.OrdinalIgnoreCase);
}

public sealed class IdentityMongoHealthCheck(IdentityMongoContext mongoContext) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            await mongoContext.Database.RunCommandAsync<BsonDocument>(new BsonDocument("ping", 1), cancellationToken: cancellationToken);
            return HealthCheckResult.Healthy("MongoDB connection is available.");
        }
        catch (Exception exception)
        {
            return HealthCheckResult.Unhealthy("MongoDB connection failed.", exception);
        }
    }
}
