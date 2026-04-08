using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ServiceMarketplace.SharedKernel.Startup;

public sealed class MongoIndexRegistrationService(
    IMongoIndexRegistration mongoIndexRegistration,
    ILogger<MongoIndexRegistrationService> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("Applying MongoDB index registrations.");
        await mongoIndexRegistration.ApplyAsync(cancellationToken);
        logger.LogInformation("MongoDB index application completed.");
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
