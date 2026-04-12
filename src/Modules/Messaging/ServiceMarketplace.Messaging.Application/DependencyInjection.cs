using Microsoft.Extensions.DependencyInjection;
using ServiceMarketplace.Messaging.Application.UseCases;

namespace ServiceMarketplace.Messaging.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddMessagingApplication(this IServiceCollection services)
    {
        services.AddScoped<EnsureConversationThreadHandler>();
        services.AddScoped<GetConversationThreadByContextHandler>();
        services.AddScoped<ListConversationMessagesHandler>();
        services.AddScoped<SendConversationMessageHandler>();
        return services;
    }
}
