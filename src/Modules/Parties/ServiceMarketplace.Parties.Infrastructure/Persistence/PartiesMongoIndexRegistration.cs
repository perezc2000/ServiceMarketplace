using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using ServiceMarketplace.SharedKernel.Configuration;
using ServiceMarketplace.SharedKernel.Diagnostics;
using ServiceMarketplace.SharedKernel.Startup;

namespace ServiceMarketplace.Parties.Infrastructure.Persistence;

public sealed class PartiesMongoIndexRegistration(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : IMongoIndexRegistration
{
    public async Task ApplyAsync(CancellationToken cancellationToken)
    {
        var prefix = mongoOptions.Value.CollectionPrefix;
        var bootstrapCollection = database.GetCollection<ModuleBootstrapStateDocument>(PartiesMongoSchema.BootstrapState(prefix));
        await bootstrapCollection.Indexes.CreateOneAsync(PartiesMongoSchema.BuildBootstrapStateIndex(prefix), cancellationToken: cancellationToken);

        await database.GetCollection<UserDocument>(PartiesMongoSchema.Users(prefix)).Indexes.CreateManyAsync(PartiesMongoSchema.BuildUserIndexes(), cancellationToken);
        await database.GetCollection<CustomerProfileDocument>(PartiesMongoSchema.CustomerProfiles(prefix)).Indexes.CreateManyAsync(PartiesMongoSchema.BuildCustomerProfileIndexes(), cancellationToken);
        await database.GetCollection<ProviderProfileDocument>(PartiesMongoSchema.ProviderProfiles(prefix)).Indexes.CreateManyAsync(PartiesMongoSchema.BuildProviderProfileIndexes(), cancellationToken);
        await database.GetCollection<UploadedDocumentDocument>(PartiesMongoSchema.UploadedDocuments(prefix)).Indexes.CreateManyAsync(PartiesMongoSchema.BuildUploadedDocumentIndexes(), cancellationToken);

        await bootstrapCollection.ReplaceOneAsync(
            document => document.ModuleName == "Parties",
            new ModuleBootstrapStateDocument { Id = "Parties-bootstrap-state", ModuleName = "Parties", BootstrappedUtc = DateTime.UtcNow },
            new ReplaceOptions { IsUpsert = true },
            cancellationToken);
    }
}

public sealed class PartiesMongoHealthCheck(IMongoDatabase database) : IHealthCheck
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
