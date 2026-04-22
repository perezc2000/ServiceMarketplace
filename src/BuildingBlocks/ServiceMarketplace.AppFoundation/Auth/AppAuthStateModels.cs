namespace ServiceMarketplace.AppFoundation.Auth;

public enum AppAuthViewState
{
    Anonymous,
    Bootstrapping,
    Authenticated,
    AccessDenied
}

public enum AppRouteAccessKind
{
    Public,
    AnonOnly,
    Protected,
    SurfaceProtected
}

public sealed record AppRouteRule(
    string Pattern,
    AppRouteAccessKind AccessKind,
    IReadOnlyCollection<string>? AllowedRoles = null,
    bool MatchPrefix = false);

public sealed record AppSurfaceAuthConfiguration(
    string SurfaceKey,
    string HomePath,
    string LoginPath,
    string? RegisterPath,
    IReadOnlyCollection<string> AllowedRoles,
    IReadOnlyCollection<AppRouteRule> RouteRules);

public sealed record PersistedAppAuthSession(
    AppAuthSession Session,
    string IdentityBaseUrl,
    string PartiesBaseUrl,
    DateTime StoredUtc);

public sealed record AppAuthBootstrapSnapshot(
    AppAuthViewState State,
    bool CanUseBiometric,
    string? KnownDisplayName = null,
    string? KnownEmail = null,
    string? Message = null);
