using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using ServiceMarketplace.SharedKernel.Configuration;
using ServiceMarketplace.SharedKernel.Diagnostics;
using ServiceMarketplace.SharedKernel.Startup;

namespace ServiceMarketplace.Notifications.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddNotificationsInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        if (configuration.GetValue<bool>("Testing:SkipMongoBootstrap"))
        {
            services.AddHealthChecks().AddCheck("notifications-mongodb", () => HealthCheckResult.Healthy("MongoDB bootstrap skipped for testing."), tags: ["ready"]);
            return services;
        }

        var mongoOptions = new MongoOptions();
        configuration.GetSection("Modules:Notifications:Mongo").Bind(mongoOptions);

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
            mongoOptions.CollectionPrefix = "notifications";
        }

        Validator.ValidateObject(mongoOptions, new ValidationContext(mongoOptions), true);

        services.AddSingleton(Options.Create(mongoOptions));
        services.AddSingleton<IMongoClient>(sp => new MongoClient(sp.GetRequiredService<IOptions<MongoOptions>>().Value.ConnectionString));
        services.AddSingleton(sp =>
        {
            var options = sp.GetRequiredService<IOptions<MongoOptions>>().Value;
            return sp.GetRequiredService<IMongoClient>().GetDatabase(options.DatabaseName);
        });
        services.AddSingleton<IMongoIndexRegistration, NotificationsMongoIndexRegistration>();
        services.AddHostedService<MongoIndexRegistrationService>();
        services.AddHealthChecks().AddCheck<NotificationsMongoHealthCheck>("notifications-mongodb", tags: ["ready"]);

        return services;
    }
}

internal sealed class NotificationsMongoIndexRegistration(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : IMongoIndexRegistration
{
    public async Task ApplyAsync(CancellationToken cancellationToken)
    {
        var collectionName = $"{mongoOptions.Value.CollectionPrefix}_bootstrap_state";
        var collection = database.GetCollection<ModuleBootstrapStateDocument>(collectionName);
        var index = new CreateIndexModel<ModuleBootstrapStateDocument>(
            Builders<ModuleBootstrapStateDocument>.IndexKeys.Ascending(document => document.ModuleName),
            new CreateIndexOptions { Unique = true, Name = $"ux_{mongoOptions.Value.CollectionPrefix}_bootstrap_state_module_name" });

        await collection.Indexes.CreateOneAsync(index, cancellationToken: cancellationToken);
        await collection.ReplaceOneAsync(
            document => document.ModuleName == "Notifications",
            new ModuleBootstrapStateDocument
            {
                Id = "Notifications-bootstrap-state",
                ModuleName = "Notifications",
                BootstrappedUtc = DateTime.UtcNow
            },
            new ReplaceOptions { IsUpsert = true },
            cancellationToken);
    }
}

internal sealed class NotificationsMongoHealthCheck(IMongoDatabase database) : IHealthCheck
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
