namespace ServiceMarketplace.AppFoundation.Auth;

public sealed record PersistedAppAuthSession(
    AppAuthSession Session,
    string IdentityBaseUrl,
    string PartiesBaseUrl,
    DateTime StoredUtc);
