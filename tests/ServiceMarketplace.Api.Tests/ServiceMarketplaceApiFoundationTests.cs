using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ServiceMarketplace.ServiceDefaults.Authentication;
using ServiceMarketplace.ServiceDefaults.Hosting;
using ServiceMarketplace.SharedKernel.Configuration;

namespace ServiceMarketplace.Api.Tests;

[TestClass]
public class ServiceMarketplaceApiFoundationTests
{
    [TestMethod]
    public void BindModuleApiOptions_UsesConfiguredBasePath()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ModuleApi:BasePath"] = "/api/identity"
            })
            .Build();

        var options = services.BindModuleApiOptions(configuration, "identity");
        var registeredOptions = services.BuildServiceProvider().GetRequiredService<IOptions<ModuleApiOptions>>();

        Assert.AreEqual("/api/identity", options.BasePath);
        Assert.AreEqual("/api/identity", registeredOptions.Value.BasePath);
    }

    [TestMethod]
    public void AuthorizationPolicies_ExposeExpectedAdminRoles()
    {
        var roles = AuthorizationPolicies.RequiredRoles[AuthorizationPolicies.AdminAccess];

        CollectionAssert.Contains(roles, "PlatformAdmin");
        CollectionAssert.Contains(roles, "SupportAgent");
        CollectionAssert.Contains(roles, "Moderator");
        CollectionAssert.Contains(roles, "FinanceOperator");
    }
}
