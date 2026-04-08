namespace ServiceMarketplace.Marketplace.Domain;

public static class MarketplaceDomainAssemblyMarker
{
    public static string AssemblyName => typeof(MarketplaceDomainAssemblyMarker).Assembly.GetName().Name ?? "ServiceMarketplace.Marketplace.Domain";
}
