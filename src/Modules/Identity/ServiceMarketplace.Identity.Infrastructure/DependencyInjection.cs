using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using MongoDB.Driver;
using ServiceMarketplace.Identity.Application.Abstractions;
using ServiceMarketplace.Identity.Infrastructure.Persistence;
using ServiceMarketplace.Identity.Infrastructure.Security;
using ServiceMarketplace.SharedKernel.Configuration;
using ServiceMarketplace.SharedKernel.Security;
using ServiceMarketplace.SharedKernel.Startup;

namespace ServiceMarketplace.Identity.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddIdentityInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        if (configuration.GetValue<bool>("Testing:SkipMongoBootstrap"))
        {
            services.AddSingleton<IPasswordHasher, PasswordHasher>();
            services.AddSingleton<IAccessTokenFactory, AccessTokenFactory>();
            services.AddSingleton<IAccessAccountRepository, InMemoryAccessAccountRepository>();
            services.AddSingleton<IAccessSessionRepository, InMemoryAccessSessionRepository>();
            services.AddScoped<IAccessTokenAuthenticator, AccessTokenAuthenticator>();
            services.AddHealthChecks().AddCheck("identity-mongodb", () => HealthCheckResult.Healthy("MongoDB bootstrap skipped for testing."), tags: ["ready"]);
            return services;
        }

        var mongoOptions = new MongoOptions();
        configuration.GetSection("Modules:Identity:Mongo").Bind(mongoOptions);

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
            mongoOptions.CollectionPrefix = "identity";
        }

        Validator.ValidateObject(mongoOptions, new ValidationContext(mongoOptions), true);

        var database = new MongoClient(mongoOptions.ConnectionString).GetDatabase(mongoOptions.DatabaseName);
        services.AddSingleton(new IdentityMongoContext(database, mongoOptions));
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<IAccessTokenFactory, AccessTokenFactory>();
        services.AddSingleton<IAccessAccountRepository, MongoAccessAccountRepository>();
        services.AddSingleton<IAccessSessionRepository, MongoAccessSessionRepository>();
        services.AddScoped<IAccessTokenAuthenticator, AccessTokenAuthenticator>();
        services.AddSingleton<IMongoIndexRegistration, IdentityMongoIndexRegistration>();
        services.AddHostedService<MongoIndexRegistrationService>();
        services.AddHealthChecks().AddCheck<IdentityMongoHealthCheck>("identity-mongodb", tags: ["ready"]);

        return services;
    }
}
