using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using ServiceMarketplace.SharedKernel.Configuration;
using ServiceMarketplace.SharedKernel.Diagnostics;
using ServiceMarketplace.SharedKernel.Startup;

namespace ServiceMarketplace.Notifications.Infrastructure.Persistence;

public sealed class NotificationsMongoIndexRegistration(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : IMongoIndexRegistration
{
    public async Task ApplyAsync(CancellationToken cancellationToken)
    {
        var prefix = mongoOptions.Value.CollectionPrefix;
        var bootstrapCollection = database.GetCollection<ModuleBootstrapStateDocument>(NotificationsMongoSchema.BootstrapState(prefix));
        await bootstrapCollection.Indexes.CreateOneAsync(NotificationsMongoSchema.BuildBootstrapStateIndex(prefix), cancellationToken: cancellationToken);
        await database.GetCollection<NotificationDocument>(NotificationsMongoSchema.Notifications(prefix)).Indexes.CreateManyAsync(NotificationsMongoSchema.BuildNotificationIndexes(), cancellationToken);
        await bootstrapCollection.ReplaceOneAsync(document => document.ModuleName == "Notifications", new ModuleBootstrapStateDocument { Id = "Notifications-bootstrap-state", ModuleName = "Notifications", BootstrappedUtc = DateTime.UtcNow }, new ReplaceOptions { IsUpsert = true }, cancellationToken);
    }
}

public sealed class NotificationsMongoHealthCheck(IMongoDatabase database) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try { await database.RunCommandAsync<BsonDocument>(new BsonDocument("ping", 1), cancellationToken: cancellationToken); return HealthCheckResult.Healthy("MongoDB connection is available."); }
        catch (Exception exception) { return HealthCheckResult.Unhealthy("MongoDB connection failed.", exception); }
    }
}
