using Microsoft.Extensions.DependencyInjection;
using ServiceMarketplace.Identity.Application.UseCases;

namespace ServiceMarketplace.Identity.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddIdentityApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<ProvisionAccessAccountHandler>();
        services.AddScoped<LoginHandler>();
        services.AddScoped<RefreshSessionHandler>();
        services.AddScoped<LogoutSessionHandler>();
        services.AddScoped<GetCurrentAccessHandler>();
        services.AddScoped<AssignRolesHandler>();
        services.AddScoped<RequestPasswordResetHandler>();
        services.AddScoped<ConfirmPasswordResetHandler>();
        services.AddScoped<RequestEmailVerificationHandler>();
        services.AddScoped<ConfirmEmailVerificationHandler>();
        return services;
    }
}
