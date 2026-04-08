namespace ServiceMarketplace.Notifications.Domain;

public static class NotificationsDomainAssemblyMarker
{
    public static string AssemblyName => typeof(NotificationsDomainAssemblyMarker).Assembly.GetName().Name ?? "ServiceMarketplace.Notifications.Domain";
}
