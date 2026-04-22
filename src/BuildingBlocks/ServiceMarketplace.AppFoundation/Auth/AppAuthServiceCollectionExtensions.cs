using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ServiceMarketplace.AppFoundation.Configuration;

namespace ServiceMarketplace.AppFoundation.Auth;

public static class AppAuthServiceCollectionExtensions
{
    public static IServiceCollection AddAppAuthFoundation(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<ApiEndpointsOptions>(configuration);
        services.AddScoped<AppAuthSessionStore>();
        services.AddScoped<AppSessionAuthenticationStateProvider>();
        services.AddScoped<Microsoft.AspNetCore.Components.Authorization.AuthenticationStateProvider>(provider => provider.GetRequiredService<AppSessionAuthenticationStateProvider>());
        services.AddScoped<AppSessionAuthService>();
        services.AddScoped<AppAuthBootstrapService>();
        services.AddScoped<IAppAuthSessionPersistence, NoOpAppAuthSessionPersistence>();
        services.AddScoped<IAppBiometricAuthService, NoOpAppBiometricAuthService>();
        services.AddScoped(_ => new HttpClient());
        services.AddScoped<AppAuthApiClient>();
        return services;
    }

    public static IServiceCollection AddAppAuthFoundation(this IServiceCollection services, ApiEndpointsOptions options)
    {
        services.AddSingleton(Options.Create(options));
        services.AddScoped<AppAuthSessionStore>();
        services.AddScoped<AppSessionAuthenticationStateProvider>();
        services.AddScoped<Microsoft.AspNetCore.Components.Authorization.AuthenticationStateProvider>(provider => provider.GetRequiredService<AppSessionAuthenticationStateProvider>());
        services.AddScoped<AppSessionAuthService>();
        services.AddScoped<AppAuthBootstrapService>();
        services.AddScoped<IAppAuthSessionPersistence, NoOpAppAuthSessionPersistence>();
        services.AddScoped<IAppBiometricAuthService, NoOpAppBiometricAuthService>();
        services.AddScoped(_ => new HttpClient());
        services.AddScoped<AppAuthApiClient>();
        return services;
    }
}
