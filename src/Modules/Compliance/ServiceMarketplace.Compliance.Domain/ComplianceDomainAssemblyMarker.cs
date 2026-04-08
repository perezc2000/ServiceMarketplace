namespace ServiceMarketplace.Compliance.Domain;

public static class ComplianceDomainAssemblyMarker
{
    public static string AssemblyName => typeof(ComplianceDomainAssemblyMarker).Assembly.GetName().Name ?? "ServiceMarketplace.Compliance.Domain";
}
