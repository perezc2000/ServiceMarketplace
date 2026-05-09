using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using ServiceMarketplace.Messaging.Application.Abstractions;
using ServiceMarketplace.Messaging.Infrastructure.Persistence;
using ServiceMarketplace.SharedKernel.Configuration;
using ServiceMarketplace.SharedKernel.Startup;

namespace ServiceMarketplace.Messaging.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddMessagingInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        if (configuration.GetValue<bool>("Testing:SkipMongoBootstrap"))
        {
            services.AddHealthChecks().AddCheck("messaging-mongodb", () => HealthCheckResult.Healthy("MongoDB bootstrap skipped for testing."), tags: ["ready"]);
            return services;
        }

        var mongoOptions = new MongoOptions();
        configuration.GetSection("Modules:Messaging:Mongo").Bind(mongoOptions);
        if (string.IsNullOrWhiteSpace(mongoOptions.ConnectionString)) mongoOptions.ConnectionString = configuration.GetConnectionString("mongodb") ?? "mongodb://localhost:27017";
        if (string.IsNullOrWhiteSpace(mongoOptions.DatabaseName)) mongoOptions.DatabaseName = "ServiceMarketplace";
        if (string.IsNullOrWhiteSpace(mongoOptions.CollectionPrefix)) mongoOptions.CollectionPrefix = "messaging";
        Validator.ValidateObject(mongoOptions, new ValidationContext(mongoOptions), true);

        services.AddSingleton(Options.Create(mongoOptions));
        services.AddSingleton<IMongoClient>(sp => new MongoClient(sp.GetRequiredService<IOptions<MongoOptions>>().Value.ConnectionString));
        services.AddSingleton(sp => sp.GetRequiredService<IMongoClient>().GetDatabase(sp.GetRequiredService<IOptions<MongoOptions>>().Value.DatabaseName));
        services.AddSingleton<IConversationThreadRepository, MongoConversationThreadRepository>();
        services.AddSingleton<IMessageRepository, MongoMessageRepository>();
        services.AddSingleton<IConversationReadStateRepository, MongoConversationReadStateRepository>();
        services.AddSingleton<IMongoIndexRegistration, MessagingMongoIndexRegistration>();
        services.AddHostedService<MongoIndexRegistrationService>();
        services.AddHealthChecks().AddCheck<MessagingMongoHealthCheck>("messaging-mongodb", tags: ["ready"]);
        return services;
    }
}
