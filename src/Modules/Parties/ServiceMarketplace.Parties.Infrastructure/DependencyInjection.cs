using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using MongoDB.Driver;
using ServiceMarketplace.Parties.Application.Abstractions;
using ServiceMarketplace.Parties.Infrastructure.Persistence;
using ServiceMarketplace.SharedKernel.Configuration;
using ServiceMarketplace.SharedKernel.Startup;

namespace ServiceMarketplace.Parties.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddPartiesInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        if (configuration.GetValue<bool>("Testing:SkipMongoBootstrap"))
        {
            services.AddSingleton<IUserRepository, InMemoryUserRepository>();
            services.AddSingleton<ICustomerProfileRepository, InMemoryCustomerProfileRepository>();
            services.AddSingleton<IProviderProfileRepository, InMemoryProviderProfileRepository>();
            services.AddSingleton<IUploadedDocumentRepository, InMemoryUploadedDocumentRepository>();
            services.AddSingleton<IPartyCommandIdempotencyRepository, InMemoryPartyCommandIdempotencyRepository>();
            services.AddHealthChecks().AddCheck("parties-mongodb", () => HealthCheckResult.Healthy("MongoDB bootstrap skipped for testing."), tags: ["ready"]);
            return services;
        }

        var mongoOptions = new MongoOptions();
        configuration.GetSection("Modules:Parties:Mongo").Bind(mongoOptions);

        if (string.IsNullOrWhiteSpace(mongoOptions.ConnectionString))
        {
            mongoOptions.ConnectionString = configuration.GetConnectionString("mongodb") ?? "mongodb://localhost:27017";
        }

        if (string.IsNullOrWhiteSpace(mongoOptions.DatabaseName))
        {
            mongoOptions.DatabaseName = "ServiceMarketplace";
        }

        if (string.IsNullOrWhiteSpace(mongoOptions.CollectionPrefix))
        {
            mongoOptions.CollectionPrefix = "parties";
        }

        Validator.ValidateObject(mongoOptions, new ValidationContext(mongoOptions), true);

        var database = new MongoClient(mongoOptions.ConnectionString).GetDatabase(mongoOptions.DatabaseName);
        services.AddSingleton(new PartiesMongoContext(database, mongoOptions));
        services.AddSingleton<IUserRepository, MongoUserRepository>();
        services.AddSingleton<ICustomerProfileRepository, MongoCustomerProfileRepository>();
        services.AddSingleton<IProviderProfileRepository, MongoProviderProfileRepository>();
        services.AddSingleton<IUploadedDocumentRepository, MongoUploadedDocumentRepository>();
        services.AddSingleton<IPartyCommandIdempotencyRepository, MongoPartyCommandIdempotencyRepository>();
        services.AddSingleton<IMongoIndexRegistration, PartiesMongoIndexRegistration>();
        services.AddHostedService<MongoIndexRegistrationService>();
        services.AddHealthChecks().AddCheck<PartiesMongoHealthCheck>("parties-mongodb", tags: ["ready"]);

        return services;
    }
}
