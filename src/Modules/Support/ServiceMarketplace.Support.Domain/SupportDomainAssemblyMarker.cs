namespace ServiceMarketplace.Support.Domain;

public static class SupportDomainAssemblyMarker
{
    public static string AssemblyName => typeof(SupportDomainAssemblyMarker).Assembly.GetName().Name ?? "ServiceMarketplace.Support.Domain";
}
