using Microsoft.Extensions.DependencyInjection;
using ServiceMarketplace.Notifications.Application.Abstractions;
using ServiceMarketplace.Notifications.Application.UseCases;

namespace ServiceMarketplace.Notifications.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddNotificationsApplication(this IServiceCollection services)
    {
        services.AddScoped<CreateInAppNotificationHandler>();
        services.AddScoped<ListNotificationsHandler>();
        services.AddScoped<MarkNotificationReadHandler>();
        services.AddScoped<MarkAllNotificationsReadHandler>();
        services.AddScoped<GetUnreadNotificationCountHandler>();
        services.AddScoped<INotificationDispatcher, NoopNotificationDispatcher>();
        return services;
    }
}
