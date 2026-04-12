using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using ServiceMarketplace.Marketplace.Application.Abstractions;
using ServiceMarketplace.Marketplace.Infrastructure.Persistence;
using ServiceMarketplace.SharedKernel.Configuration;
using ServiceMarketplace.SharedKernel.Startup;

namespace ServiceMarketplace.Marketplace.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddMarketplaceInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        if (configuration.GetValue<bool>("Testing:SkipMongoBootstrap"))
        {
            services.AddHealthChecks().AddCheck("marketplace-mongodb", () => HealthCheckResult.Healthy("MongoDB bootstrap skipped for testing."), tags: ["ready"]);
            return services;
        }

        var mongoOptions = new MongoOptions();
        configuration.GetSection("Modules:Marketplace:Mongo").Bind(mongoOptions);
        if (string.IsNullOrWhiteSpace(mongoOptions.ConnectionString)) mongoOptions.ConnectionString = configuration.GetConnectionString("mongodb") ?? "mongodb://localhost:27017";
        if (string.IsNullOrWhiteSpace(mongoOptions.DatabaseName)) mongoOptions.DatabaseName = "ServiceMarketplace";
        if (string.IsNullOrWhiteSpace(mongoOptions.CollectionPrefix)) mongoOptions.CollectionPrefix = "marketplace";
        Validator.ValidateObject(mongoOptions, new ValidationContext(mongoOptions), true);

        services.AddSingleton(Options.Create(mongoOptions));
        services.AddSingleton<IMongoClient>(sp => new MongoClient(sp.GetRequiredService<IOptions<MongoOptions>>().Value.ConnectionString));
        services.AddSingleton(sp => sp.GetRequiredService<IMongoClient>().GetDatabase(sp.GetRequiredService<IOptions<MongoOptions>>().Value.DatabaseName));
        services.AddSingleton<IServiceCategoryRepository, MongoServiceCategoryRepository>();
        services.AddSingleton<IServiceOfferingRepository, MongoServiceOfferingRepository>();
        services.AddSingleton<IServiceOfferingSearchRepository, MongoServiceOfferingSearchRepository>();
        services.AddSingleton<IQuoteRequestRepository, MongoQuoteRequestRepository>();
        services.AddSingleton<IQuoteRepository, MongoQuoteRepository>();
        services.AddSingleton<IQuoteAcceptanceRepository, MongoQuoteAcceptanceRepository>();
        services.AddSingleton<IBookingRepository, MongoBookingRepository>();
        services.AddSingleton<IReviewRepository, MongoReviewRepository>();
        services.AddSingleton<IRatingSummaryRepository, MongoRatingSummaryRepository>();
        services.AddSingleton<IMongoIndexRegistration, MarketplaceMongoIndexRegistration>();
        services.AddHostedService<MongoIndexRegistrationService>();
        services.AddHealthChecks().AddCheck<MarketplaceMongoHealthCheck>("marketplace-mongodb", tags: ["ready"]);
        return services;
    }
}
