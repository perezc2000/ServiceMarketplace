namespace ServiceMarketplace.Commerce.Domain;

public static class CommerceDomainAssemblyMarker
{
    public static string AssemblyName => typeof(CommerceDomainAssemblyMarker).Assembly.GetName().Name ?? "ServiceMarketplace.Commerce.Domain";
}
