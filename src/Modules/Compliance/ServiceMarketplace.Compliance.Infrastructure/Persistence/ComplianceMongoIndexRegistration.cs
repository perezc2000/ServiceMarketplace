using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using ServiceMarketplace.SharedKernel.Configuration;
using ServiceMarketplace.SharedKernel.Diagnostics;
using ServiceMarketplace.SharedKernel.Startup;

namespace ServiceMarketplace.Compliance.Infrastructure.Persistence;

public sealed class ComplianceMongoIndexRegistration(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : IMongoIndexRegistration
{
    public async Task ApplyAsync(CancellationToken cancellationToken)
    {
        var prefix = mongoOptions.Value.CollectionPrefix;
        var bootstrapCollection = database.GetCollection<ModuleBootstrapStateDocument>(ComplianceMongoSchema.BootstrapState(prefix));
        await bootstrapCollection.Indexes.CreateOneAsync(ComplianceMongoSchema.BuildBootstrapStateIndex(prefix), cancellationToken: cancellationToken);
        await database.GetCollection<AuditEntryDocument>(ComplianceMongoSchema.AuditEntries(prefix)).Indexes.CreateManyAsync(ComplianceMongoSchema.BuildAuditEntryIndexes(), cancellationToken);
        await bootstrapCollection.ReplaceOneAsync(document => document.ModuleName == "Compliance", new ModuleBootstrapStateDocument { Id = "Compliance-bootstrap-state", ModuleName = "Compliance", BootstrappedUtc = DateTime.UtcNow }, new ReplaceOptions { IsUpsert = true }, cancellationToken);
    }
}

public sealed class ComplianceMongoHealthCheck(IMongoDatabase database) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try { await database.RunCommandAsync<BsonDocument>(new BsonDocument("ping", 1), cancellationToken: cancellationToken); return HealthCheckResult.Healthy("MongoDB connection is available."); }
        catch (Exception exception) { return HealthCheckResult.Unhealthy("MongoDB connection failed.", exception); }
    }
}
