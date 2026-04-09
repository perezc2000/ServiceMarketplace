using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using ServiceMarketplace.SharedKernel.Configuration;
using ServiceMarketplace.SharedKernel.Diagnostics;
using ServiceMarketplace.SharedKernel.Startup;

namespace ServiceMarketplace.Commerce.Infrastructure.Persistence;

public sealed class CommerceMongoIndexRegistration(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : IMongoIndexRegistration
{
    public async Task ApplyAsync(CancellationToken cancellationToken)
    {
        var prefix = mongoOptions.Value.CollectionPrefix;
        var bootstrapCollection = database.GetCollection<ModuleBootstrapStateDocument>(CommerceMongoSchema.BootstrapState(prefix));
        await bootstrapCollection.Indexes.CreateOneAsync(CommerceMongoSchema.BuildBootstrapStateIndex(prefix), cancellationToken: cancellationToken);
        await database.GetCollection<SubscriptionPlanDocument>(CommerceMongoSchema.SubscriptionPlans(prefix)).Indexes.CreateManyAsync(CommerceMongoSchema.BuildSubscriptionPlanIndexes(), cancellationToken);
        await database.GetCollection<CustomerSubscriptionDocument>(CommerceMongoSchema.CustomerSubscriptions(prefix)).Indexes.CreateManyAsync(CommerceMongoSchema.BuildCustomerSubscriptionIndexes(), cancellationToken);
        await database.GetCollection<PaymentTransactionDocument>(CommerceMongoSchema.PaymentTransactions(prefix)).Indexes.CreateManyAsync(CommerceMongoSchema.BuildPaymentTransactionIndexes(), cancellationToken);
        await database.GetCollection<PayoutDocument>(CommerceMongoSchema.Payouts(prefix)).Indexes.CreateManyAsync(CommerceMongoSchema.BuildPayoutIndexes(), cancellationToken);
        await database.GetCollection<DisputeDocument>(CommerceMongoSchema.Disputes(prefix)).Indexes.CreateManyAsync(CommerceMongoSchema.BuildDisputeIndexes(), cancellationToken);
        await bootstrapCollection.ReplaceOneAsync(document => document.ModuleName == "Commerce", new ModuleBootstrapStateDocument { Id = "Commerce-bootstrap-state", ModuleName = "Commerce", BootstrappedUtc = DateTime.UtcNow }, new ReplaceOptions { IsUpsert = true }, cancellationToken);
    }
}

public sealed class CommerceMongoHealthCheck(IMongoDatabase database) : IHealthCheck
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
