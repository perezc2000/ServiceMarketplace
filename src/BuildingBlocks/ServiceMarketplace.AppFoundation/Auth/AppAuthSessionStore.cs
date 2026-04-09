namespace ServiceMarketplace.AppFoundation.Auth;

public sealed class AppAuthSessionStore
{
    public string IdentityBaseUrl { get; private set; } = string.Empty;
    public string PartiesBaseUrl { get; private set; } = string.Empty;
    public AppAuthSession? Session { get; private set; }
    public bool IsAuthenticated => Session is not null;

    public void RememberEndpoints(string identityBaseUrl, string partiesBaseUrl)
    {
        IdentityBaseUrl = Normalize(identityBaseUrl);
        PartiesBaseUrl = Normalize(partiesBaseUrl);
    }

    public void SetSession(AppAuthSession session, string identityBaseUrl, string partiesBaseUrl)
    {
        Session = session;
        RememberEndpoints(identityBaseUrl, partiesBaseUrl);
    }

    public bool HasAnyRole(params string[] roles)
        => Session?.User.Roles.Any(current => roles.Contains(current, StringComparer.OrdinalIgnoreCase)) == true;

    public void Clear() => Session = null;

    private static string Normalize(string value) => value.Trim().TrimEnd('/');
}
