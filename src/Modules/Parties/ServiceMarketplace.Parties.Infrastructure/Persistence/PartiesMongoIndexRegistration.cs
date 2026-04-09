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
        await bootstrapCollection.Indexes.CreateOneAsync(PartiesMongoSchema.BuildBootstrapStateIndex(prefix), cancellationToken: cancellationToken);

        await database.GetCollection<UserDocument>(PartiesMongoSchema.Users(prefix)).Indexes.CreateManyAsync(PartiesMongoSchema.BuildUserIndexes(), cancellationToken);
        await database.GetCollection<CustomerProfileDocument>(PartiesMongoSchema.CustomerProfiles(prefix)).Indexes.CreateManyAsync(PartiesMongoSchema.BuildCustomerProfileIndexes(), cancellationToken);
        await database.GetCollection<ProviderProfileDocument>(PartiesMongoSchema.ProviderProfiles(prefix)).Indexes.CreateManyAsync(PartiesMongoSchema.BuildProviderProfileIndexes(), cancellationToken);
        await database.GetCollection<UploadedDocumentDocument>(PartiesMongoSchema.UploadedDocuments(prefix)).Indexes.CreateManyAsync(PartiesMongoSchema.BuildUploadedDocumentIndexes(), cancellationToken);
        await database.GetCollection<PartyCommandIdempotencyDocument>(PartiesMongoSchema.CommandIdempotency(prefix)).Indexes.CreateManyAsync(PartiesMongoSchema.BuildCommandIdempotencyIndexes(), cancellationToken);

        await bootstrapCollection.ReplaceOneAsync(
            document => document.ModuleName == "Parties",
            new ModuleBootstrapStateDocument { Id = "Parties-bootstrap-state", ModuleName = "Parties", BootstrappedUtc = DateTime.UtcNow },
            new ReplaceOptions { IsUpsert = true },
            cancellationToken);
    }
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
