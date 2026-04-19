using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ServiceMarketplace.SharedUI.Foundations.Theme;
using Syncfusion.Blazor;

namespace ServiceMarketplace.SharedUI.Theme;

public static class SharedUiServiceCollectionExtensions
{
    public static SyncfusionLicenseRegistrationResult AddServiceMarketplaceSharedUi(this IServiceCollection services, IConfiguration configuration, string? environmentName = null)
    {
        services.Configure<SyncfusionUiOptions>(configuration.GetSection(SyncfusionUiOptions.SectionName));
        services.AddSyncfusionBlazor();
        services.AddSingleton(UiThemeBridge.BuildCssVariables());
        var registration = SyncfusionLicenseBootstrapper.Register(configuration, environmentName);
        services.AddSingleton(registration);
        return registration;
    }
}
