using Microsoft.Extensions.DependencyInjection;

namespace ServiceMarketplace.Identity.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddIdentityApplication(this IServiceCollection services)
    {
        return services;
    }
}
