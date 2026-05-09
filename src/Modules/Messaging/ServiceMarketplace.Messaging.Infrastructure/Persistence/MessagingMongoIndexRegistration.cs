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
        var threadCollection = database.GetCollection<ConversationThreadDocument>(MessagingMongoSchema.ConversationThreads(prefix));
        await bootstrapCollection.Indexes.CreateOneAsync(MessagingMongoSchema.BuildBootstrapStateIndex(prefix), cancellationToken: cancellationToken);
        await DropIndexIfExistsAsync(threadCollection, "ix_messaging_conversation_threads_related_entity", cancellationToken);
        await threadCollection.Indexes.CreateManyAsync(MessagingMongoSchema.BuildConversationThreadIndexes(), cancellationToken);
        await database.GetCollection<MessageDocument>(MessagingMongoSchema.Messages(prefix)).Indexes.CreateManyAsync(MessagingMongoSchema.BuildMessageIndexes(), cancellationToken);
        await database.GetCollection<ConversationReadStateDocument>(MessagingMongoSchema.ConversationReadStates(prefix)).Indexes.CreateManyAsync(MessagingMongoSchema.BuildConversationReadStateIndexes(), cancellationToken);
        await bootstrapCollection.ReplaceOneAsync(document => document.ModuleName == "Messaging", new ModuleBootstrapStateDocument { Id = "Messaging-bootstrap-state", ModuleName = "Messaging", BootstrappedUtc = DateTime.UtcNow }, new ReplaceOptions { IsUpsert = true }, cancellationToken);
    }

    private static async Task DropIndexIfExistsAsync<TDocument>(
        IMongoCollection<TDocument> collection,
        string indexName,
        CancellationToken cancellationToken)
    {
        var indexes = await collection.Indexes.ListAsync(cancellationToken);
        var documents = await indexes.ToListAsync(cancellationToken);
        if (documents.Any(document => document.TryGetValue("name", out var name) && name.IsString && string.Equals(name.AsString, indexName, StringComparison.Ordinal)))
        {
            await collection.Indexes.DropOneAsync(indexName, cancellationToken);
        }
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
