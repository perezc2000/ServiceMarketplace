namespace ServiceMarketplace.Parties.Domain;

public static class PartiesDomainAssemblyMarker
{
    public static string AssemblyName => typeof(PartiesDomainAssemblyMarker).Assembly.GetName().Name ?? "ServiceMarketplace.Parties.Domain";
}
