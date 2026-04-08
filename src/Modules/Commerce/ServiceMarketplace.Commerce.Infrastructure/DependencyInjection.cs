using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using ServiceMarketplace.Commerce.Application.Abstractions;
using ServiceMarketplace.Commerce.Infrastructure.Persistence;
using ServiceMarketplace.SharedKernel.Configuration;
using ServiceMarketplace.SharedKernel.Startup;

namespace ServiceMarketplace.Commerce.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddCommerceInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        if (configuration.GetValue<bool>("Testing:SkipMongoBootstrap"))
        {
            services.AddHealthChecks().AddCheck("commerce-mongodb", () => HealthCheckResult.Healthy("MongoDB bootstrap skipped for testing."), tags: ["ready"]);
            return services;
        }

        var mongoOptions = new MongoOptions();
        configuration.GetSection("Modules:Commerce:Mongo").Bind(mongoOptions);
        if (string.IsNullOrWhiteSpace(mongoOptions.ConnectionString)) mongoOptions.ConnectionString = configuration.GetConnectionString("mongodb") ?? "mongodb://localhost:27017";
        if (string.IsNullOrWhiteSpace(mongoOptions.DatabaseName)) mongoOptions.DatabaseName = "ServiceMarketplace";
        if (string.IsNullOrWhiteSpace(mongoOptions.CollectionPrefix)) mongoOptions.CollectionPrefix = "commerce";
        Validator.ValidateObject(mongoOptions, new ValidationContext(mongoOptions), true);

        services.AddSingleton(Options.Create(mongoOptions));
        services.AddSingleton<IMongoClient>(sp => new MongoClient(sp.GetRequiredService<IOptions<MongoOptions>>().Value.ConnectionString));
        services.AddSingleton(sp => sp.GetRequiredService<IMongoClient>().GetDatabase(sp.GetRequiredService<IOptions<MongoOptions>>().Value.DatabaseName));
        services.AddSingleton<ISubscriptionPlanRepository, MongoSubscriptionPlanRepository>();
        services.AddSingleton<ICustomerSubscriptionRepository, MongoCustomerSubscriptionRepository>();
        services.AddSingleton<IPaymentTransactionRepository, MongoPaymentTransactionRepository>();
        services.AddSingleton<IPayoutRepository, MongoPayoutRepository>();
        services.AddSingleton<IDisputeRepository, MongoDisputeRepository>();
        services.AddSingleton<IMongoIndexRegistration, CommerceMongoIndexRegistration>();
        services.AddHostedService<MongoIndexRegistrationService>();
        services.AddHealthChecks().AddCheck<CommerceMongoHealthCheck>("commerce-mongodb", tags: ["ready"]);
        return services;
    }
}
