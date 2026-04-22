using Microsoft.Extensions.Logging;
using Microsoft.Maui.Devices;
using ServiceMarketplace.AppFoundation.Auth;
using ServiceMarketplace.AppFoundation.Configuration;
using ServiceMarketplace.Mobile.Customer.Auth;
using ServiceMarketplace.SharedUI.Theme;

namespace ServiceMarketplace.Mobile.Customer;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
			});

		builder.Services.AddMauiBlazorWebView();
        builder.Services.AddAuthorizationCore();
        builder.Services.AddAppAuthFoundation(CreateApiEndpointsOptions());
        builder.Services.AddScoped<IAppAuthSessionPersistence, MobileAppAuthSessionPersistence>();
        builder.Services.AddScoped<IAppBiometricAuthService, MobileBiometricAuthService>();
        builder.Services.AddServiceMarketplaceSharedUi(builder.Configuration);

#if DEBUG
		builder.Services.AddBlazorWebViewDeveloperTools();
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}

    private static ApiEndpointsOptions CreateApiEndpointsOptions()
    {
        var hostBaseUrl = DeviceInfo.Platform == DevicePlatform.Android
            ? "http://10.0.2.2"
            : "http://localhost";

        return new ApiEndpointsOptions
        {
            IdentityBaseUrl = $"{hostBaseUrl}:5268",
            PartiesBaseUrl = $"{hostBaseUrl}:5013",
            MarketplaceBaseUrl = $"{hostBaseUrl}:5198",
            BookingBaseUrl = $"{hostBaseUrl}:5230",
            ReputationBaseUrl = $"{hostBaseUrl}:5240",
            MessagingBaseUrl = $"{hostBaseUrl}:5215"
        };
    }
}
