using Microsoft.Extensions.DependencyInjection;

namespace ServiceMarketplace.Messaging.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddMessagingApplication(this IServiceCollection services)
    {
        return services;
    }
}
