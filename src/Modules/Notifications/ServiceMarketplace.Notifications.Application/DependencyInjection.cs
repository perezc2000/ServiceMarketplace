using Microsoft.Extensions.DependencyInjection;

namespace ServiceMarketplace.Notifications.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddNotificationsApplication(this IServiceCollection services)
    {
        return services;
    }
}
