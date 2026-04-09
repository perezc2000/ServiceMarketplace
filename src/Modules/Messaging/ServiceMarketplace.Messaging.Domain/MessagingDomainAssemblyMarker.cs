namespace ServiceMarketplace.Messaging.Domain;

public static class MessagingDomainAssemblyMarker
{
    public static string AssemblyName => typeof(MessagingDomainAssemblyMarker).Assembly.GetName().Name ?? "ServiceMarketplace.Messaging.Domain";
}
