using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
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

        services.AddSingleton(Options.Create(mongoOptions));
        services.AddSingleton<IMongoClient>(sp => new MongoClient(sp.GetRequiredService<IOptions<MongoOptions>>().Value.ConnectionString));
        services.AddSingleton(sp => sp.GetRequiredService<IMongoClient>().GetDatabase(sp.GetRequiredService<IOptions<MongoOptions>>().Value.DatabaseName));
        services.AddSingleton<IUserRepository, MongoUserRepository>();
        services.AddSingleton<ICustomerProfileRepository, MongoCustomerProfileRepository>();
        services.AddSingleton<IProviderProfileRepository, MongoProviderProfileRepository>();
        services.AddSingleton<IUploadedDocumentRepository, MongoUploadedDocumentRepository>();
        services.AddSingleton<IMongoIndexRegistration, PartiesMongoIndexRegistration>();
        services.AddHostedService<MongoIndexRegistrationService>();
        services.AddHealthChecks().AddCheck<PartiesMongoHealthCheck>("parties-mongodb", tags: ["ready"]);

        return services;
    }
}
