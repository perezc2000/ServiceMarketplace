using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using ServiceMarketplace.SharedKernel.Configuration;
using ServiceMarketplace.SharedKernel.Diagnostics;
using ServiceMarketplace.SharedKernel.Startup;

namespace ServiceMarketplace.Messaging.Infrastructure.Persistence;

public sealed class MessagingMongoIndexRegistration(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : IMongoIndexRegistration
{
    public async Task ApplyAsync(CancellationToken cancellationToken)
    {
        var prefix = mongoOptions.Value.CollectionPrefix;
        var bootstrapCollection = database.GetCollection<ModuleBootstrapStateDocument>(MessagingMongoSchema.BootstrapState(prefix));
        await bootstrapCollection.Indexes.CreateOneAsync(MessagingMongoSchema.BuildBootstrapStateIndex(prefix), cancellationToken: cancellationToken);
        await database.GetCollection<ConversationThreadDocument>(MessagingMongoSchema.ConversationThreads(prefix)).Indexes.CreateManyAsync(MessagingMongoSchema.BuildConversationThreadIndexes(), cancellationToken);
        await database.GetCollection<MessageDocument>(MessagingMongoSchema.Messages(prefix)).Indexes.CreateManyAsync(MessagingMongoSchema.BuildMessageIndexes(), cancellationToken);
        await bootstrapCollection.ReplaceOneAsync(document => document.ModuleName == "Messaging", new ModuleBootstrapStateDocument { Id = "Messaging-bootstrap-state", ModuleName = "Messaging", BootstrappedUtc = DateTime.UtcNow }, new ReplaceOptions { IsUpsert = true }, cancellationToken);
    }
}

public sealed class MessagingMongoHealthCheck(IMongoDatabase database) : IHealthCheck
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
