using Microsoft.Extensions.Configuration;
using ServiceMarketplace.SharedUI.Theme;

namespace ServiceMarketplace.SharedUI.Tests;

[TestClass]
public sealed class SyncfusionLicenseBootstrapperTests
{
    [TestMethod]
    public void ResolveEffectiveLicenseKey_PrefersEnvironmentVariable_OverConfiguration()
    {
        var previous = Environment.GetEnvironmentVariable("SyncfusionLicenseKey");
        try
        {
            Environment.SetEnvironmentVariable("SyncfusionLicenseKey", "env-license");
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Syncfusion:LicenseKey"] = "config-license"
                })
                .Build();

            var effective = SyncfusionLicenseBootstrapper.ResolveEffectiveLicenseKey(configuration);

            Assert.AreEqual("env-license", effective);
        }
        finally
        {
            Environment.SetEnvironmentVariable("SyncfusionLicenseKey", previous);
        }
    }

    [TestMethod]
    public void Register_ReturnsWarning_WhenLicenseIsMissingOutsideProduction()
    {
        var previous = Environment.GetEnvironmentVariable("SyncfusionLicenseKey");
        try
        {
            Environment.SetEnvironmentVariable("SyncfusionLicenseKey", null);
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Syncfusion:ThrowOnMissingLicenseKey"] = "false"
                })
                .Build();

            var result = SyncfusionLicenseBootstrapper.Register(configuration, "Development");

            Assert.IsFalse(result.IsRegistered);
            Assert.AreEqual("Missing", result.Source);
            StringAssert.Contains(result.Message, "Syncfusion license key was not configured");
        }
        finally
        {
            Environment.SetEnvironmentVariable("SyncfusionLicenseKey", previous);
        }
    }

    [TestMethod]
    public void Register_Throws_WhenLicenseIsMissingInProduction()
    {
        var previous = Environment.GetEnvironmentVariable("SyncfusionLicenseKey");
        try
        {
            Environment.SetEnvironmentVariable("SyncfusionLicenseKey", null);
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Syncfusion:ThrowOnMissingLicenseKey"] = "false"
                })
                .Build();

            try
            {
                SyncfusionLicenseBootstrapper.Register(configuration, "Production");
                Assert.Fail("Expected missing production license configuration to throw.");
            }
            catch (InvalidOperationException exception)
            {
                StringAssert.Contains(exception.Message, "Syncfusion license key was not configured");
            }
        }
        finally
        {
            Environment.SetEnvironmentVariable("SyncfusionLicenseKey", previous);
        }
    }
}
