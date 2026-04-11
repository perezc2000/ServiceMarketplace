using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Syncfusion.Licensing;

namespace ServiceMarketplace.SharedUI.Theme;

public static class SyncfusionLicenseBootstrapper
{
    private static int _registrationAttempted;

    public static SyncfusionLicenseRegistrationResult Register(IConfiguration configuration, string? environmentName = null)
    {
        var options = configuration.GetSection(SyncfusionUiOptions.SectionName).Get<SyncfusionUiOptions>() ?? new SyncfusionUiOptions();
        var environmentKey = Environment.GetEnvironmentVariable("SyncfusionLicenseKey");
        var configurationKey = configuration["Syncfusion:LicenseKey"];
        var effectiveKey = !string.IsNullOrWhiteSpace(environmentKey)
            ? environmentKey
            : string.IsNullOrWhiteSpace(configurationKey)
                ? options.LicenseKey
                : configurationKey;

        if (!string.IsNullOrWhiteSpace(effectiveKey))
        {
            if (Interlocked.Exchange(ref _registrationAttempted, 1) == 0)
            {
                SyncfusionLicenseProvider.RegisterLicense(effectiveKey);
            }

            var source = !string.IsNullOrWhiteSpace(environmentKey)
                ? "EnvironmentVariable:SyncfusionLicenseKey"
                : string.IsNullOrWhiteSpace(configurationKey)
                    ? "Options:Syncfusion"
                    : "Configuration:Syncfusion:LicenseKey";

            return new SyncfusionLicenseRegistrationResult(
                true,
                source,
                "Syncfusion license registered successfully.");
        }

        var shouldThrow = options.ThrowOnMissingLicenseKey
            || string.Equals(environmentName, Environments.Production, StringComparison.OrdinalIgnoreCase);

        var message = "Syncfusion license key was not configured. Set SyncfusionLicenseKey or Syncfusion:LicenseKey before rendering SharedUI components.";
        if (shouldThrow)
        {
            throw new InvalidOperationException(message);
        }

        return new SyncfusionLicenseRegistrationResult(false, "Missing", message);
    }

    internal static string? ResolveEffectiveLicenseKey(IConfiguration configuration)
    {
        var options = configuration.GetSection(SyncfusionUiOptions.SectionName).Get<SyncfusionUiOptions>() ?? new SyncfusionUiOptions();
        var environmentKey = Environment.GetEnvironmentVariable("SyncfusionLicenseKey");
        if (!string.IsNullOrWhiteSpace(environmentKey))
        {
            return environmentKey;
        }

        var configurationKey = configuration["Syncfusion:LicenseKey"];
        return string.IsNullOrWhiteSpace(configurationKey)
            ? options.LicenseKey
            : configurationKey;
    }
}
