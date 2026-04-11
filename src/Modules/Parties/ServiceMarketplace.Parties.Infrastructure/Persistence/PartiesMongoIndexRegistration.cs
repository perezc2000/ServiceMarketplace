using Microsoft.Extensions.Diagnostics.HealthChecks;
using MongoDB.Bson;
using MongoDB.Driver;
using ServiceMarketplace.SharedKernel.Diagnostics;
using ServiceMarketplace.SharedKernel.Startup;

namespace ServiceMarketplace.Parties.Infrastructure.Persistence;

public sealed class PartiesMongoIndexRegistration(PartiesMongoContext mongoContext) : IMongoIndexRegistration
{
    public async Task ApplyAsync(CancellationToken cancellationToken)
    {
        var prefix = mongoContext.Options.CollectionPrefix;
        var database = mongoContext.Database;
        var bootstrapCollection = database.GetCollection<ModuleBootstrapStateDocument>(PartiesMongoSchema.BootstrapState(prefix));
        await CreateOneResilientAsync(bootstrapCollection, PartiesMongoSchema.BuildBootstrapStateIndex(prefix), cancellationToken);

        await CreateManyResilientAsync(database.GetCollection<UserDocument>(PartiesMongoSchema.Users(prefix)), PartiesMongoSchema.BuildUserIndexes(), cancellationToken);
        await CreateManyResilientAsync(database.GetCollection<CustomerProfileDocument>(PartiesMongoSchema.CustomerProfiles(prefix)), PartiesMongoSchema.BuildCustomerProfileIndexes(), cancellationToken);

        var providerCollection = database.GetCollection<ProviderProfileDocument>(PartiesMongoSchema.ProviderProfiles(prefix));
        await DropLegacyIndexIfExistsAsync(providerCollection, "ix_parties_provider_profiles_visibility_category_zone", cancellationToken);
        await DropLegacyIndexIfExistsAsync(providerCollection, "ix_parties_provider_profiles_visibility_zone_verification", cancellationToken);
        await CreateManyResilientAsync(providerCollection, PartiesMongoSchema.BuildProviderProfileIndexes(), cancellationToken);

        await CreateManyResilientAsync(database.GetCollection<UploadedDocumentDocument>(PartiesMongoSchema.UploadedDocuments(prefix)), PartiesMongoSchema.BuildUploadedDocumentIndexes(), cancellationToken);
        await CreateManyResilientAsync(database.GetCollection<PartyCommandIdempotencyDocument>(PartiesMongoSchema.CommandIdempotency(prefix)), PartiesMongoSchema.BuildCommandIdempotencyIndexes(), cancellationToken);

        await bootstrapCollection.ReplaceOneAsync(
            document => document.ModuleName == "Parties",
            new ModuleBootstrapStateDocument { Id = "Parties-bootstrap-state", ModuleName = "Parties", BootstrappedUtc = DateTime.UtcNow },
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

    private static async Task DropLegacyIndexIfExistsAsync<TDocument>(
        IMongoCollection<TDocument> collection,
        string indexName,
        CancellationToken cancellationToken)
    {
        var indexes = await collection.Indexes.ListAsync(cancellationToken);
        var definitions = await indexes.ToListAsync(cancellationToken);
        if (definitions.Any(document => string.Equals(document["name"].AsString, indexName, StringComparison.Ordinal)))
        {
            await collection.Indexes.DropOneAsync(indexName, cancellationToken);
        }
    }

    private static bool HasNamedIndexShapeConflict(MongoCommandException exception)
        => exception.Message.Contains("existing index has the same name as the requested index", StringComparison.OrdinalIgnoreCase);
}

public sealed class PartiesMongoHealthCheck(PartiesMongoContext mongoContext) : IHealthCheck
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
