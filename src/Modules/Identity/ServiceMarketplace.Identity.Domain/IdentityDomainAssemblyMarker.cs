namespace ServiceMarketplace.Identity.Domain;

public static class IdentityDomainAssemblyMarker
{
    public static string AssemblyName => typeof(IdentityDomainAssemblyMarker).Assembly.GetName().Name ?? "ServiceMarketplace.Identity.Domain";
}
