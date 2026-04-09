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
        await bootstrapCollection.Indexes.CreateOneAsync(IdentityMongoSchema.BuildBootstrapStateIndex(prefix), cancellationToken: cancellationToken);
        await database.GetCollection<AccessAccountDocument>(IdentityMongoSchema.AccessAccounts(prefix)).Indexes.CreateManyAsync(IdentityMongoSchema.BuildAccessAccountIndexes(), cancellationToken);
        await database.GetCollection<AccessSessionDocument>(IdentityMongoSchema.AccessSessions(prefix)).Indexes.CreateManyAsync(IdentityMongoSchema.BuildAccessSessionIndexes(), cancellationToken);

        await bootstrapCollection.ReplaceOneAsync(
            document => document.ModuleName == "Identity",
            new ModuleBootstrapStateDocument { Id = "Identity-bootstrap-state", ModuleName = "Identity", BootstrappedUtc = DateTime.UtcNow },
            new ReplaceOptions { IsUpsert = true },
            cancellationToken);
    }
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
