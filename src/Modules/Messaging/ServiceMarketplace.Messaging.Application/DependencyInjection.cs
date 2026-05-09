using Microsoft.Extensions.DependencyInjection;
using ServiceMarketplace.Messaging.Application.Abstractions;
using ServiceMarketplace.Messaging.Application.UseCases;

namespace ServiceMarketplace.Messaging.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddMessagingApplication(this IServiceCollection services)
    {
        services.AddScoped<EnsureConversationThreadHandler>();
        services.AddScoped<GetConversationThreadByContextHandler>();
        services.AddScoped<ListConversationsForParticipantHandler>();
        services.AddScoped<ListConversationMessagesHandler>();
        services.AddScoped<SendConversationMessageHandler>();
        services.AddScoped<AddSystemConversationMessageHandler>();
        services.AddScoped<MarkConversationReadHandler>();
        services.AddScoped<GetUnreadMessageCountHandler>();
        services.AddScoped<CloseConversationHandler>();
        services.AddScoped<ArchiveConversationHandler>();
        services.AddScoped<IMessageRealtimeNotifier, NoopMessageRealtimeNotifier>();
        return services;
    }
}
