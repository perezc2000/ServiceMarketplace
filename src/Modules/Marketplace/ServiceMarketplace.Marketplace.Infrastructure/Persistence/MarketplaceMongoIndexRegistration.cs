using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using ServiceMarketplace.SharedKernel.Configuration;
using ServiceMarketplace.SharedKernel.Diagnostics;
using ServiceMarketplace.SharedKernel.Startup;

namespace ServiceMarketplace.Marketplace.Infrastructure.Persistence;

public sealed class MarketplaceMongoIndexRegistration(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : IMongoIndexRegistration
{
    public async Task ApplyAsync(CancellationToken cancellationToken)
    {
        var prefix = mongoOptions.Value.CollectionPrefix;
        var bootstrapCollection = database.GetCollection<ModuleBootstrapStateDocument>(MarketplaceMongoSchema.BootstrapState(prefix));
        await bootstrapCollection.Indexes.CreateOneAsync(MarketplaceMongoSchema.BuildBootstrapStateIndex(prefix), cancellationToken: cancellationToken);
        await database.GetCollection<ServiceCategoryDocument>(MarketplaceMongoSchema.ServiceCategories(prefix)).Indexes.CreateManyAsync(MarketplaceMongoSchema.BuildServiceCategoryIndexes(), cancellationToken);
        await database.GetCollection<ServiceOfferingDocument>(MarketplaceMongoSchema.ServiceOfferings(prefix)).Indexes.CreateManyAsync(MarketplaceMongoSchema.BuildServiceOfferingIndexes(), cancellationToken);
        await database.GetCollection<QuoteRequestDocument>(MarketplaceMongoSchema.QuoteRequests(prefix)).Indexes.CreateManyAsync(MarketplaceMongoSchema.BuildQuoteRequestIndexes(), cancellationToken);
        await database.GetCollection<QuoteDocument>(MarketplaceMongoSchema.Quotes(prefix)).Indexes.CreateManyAsync(MarketplaceMongoSchema.BuildQuoteIndexes(), cancellationToken);
        await database.GetCollection<BookingDocument>(MarketplaceMongoSchema.Bookings(prefix)).Indexes.CreateManyAsync(MarketplaceMongoSchema.BuildBookingIndexes(), cancellationToken);
        await database.GetCollection<ReviewDocument>(MarketplaceMongoSchema.Reviews(prefix)).Indexes.CreateManyAsync(MarketplaceMongoSchema.BuildReviewIndexes(), cancellationToken);
        await database.GetCollection<RatingSummaryDocument>(MarketplaceMongoSchema.RatingSummaries(prefix)).Indexes.CreateManyAsync(MarketplaceMongoSchema.BuildRatingSummaryIndexes(), cancellationToken);
        await bootstrapCollection.ReplaceOneAsync(document => document.ModuleName == "Marketplace", new ModuleBootstrapStateDocument { Id = "Marketplace-bootstrap-state", ModuleName = "Marketplace", BootstrappedUtc = DateTime.UtcNow }, new ReplaceOptions { IsUpsert = true }, cancellationToken);
    }
}

public sealed class MarketplaceMongoHealthCheck(IMongoDatabase database) : IHealthCheck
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
