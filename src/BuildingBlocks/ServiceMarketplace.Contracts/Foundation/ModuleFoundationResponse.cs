namespace ServiceMarketplace.Contracts.Foundation;

public sealed record ModuleFoundationResponse(
    string Module,
    string Status,
    string BasePath,
    string AuthenticationScheme,
    string[] RequiredRoles);
