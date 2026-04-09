namespace ServiceMarketplace.AppFoundation.Auth;

public sealed record AppAuthenticatedUser(
    string UserId,
    string Email,
    string DisplayName,
    string[] Roles,
    string[] Permissions,
    bool EmailVerified,
    string? CustomerProfileId,
    string? ProviderProfileId,
    string? PublicSlug,
    string? PublicDisplayName,
    bool IsProviderVisible);

public sealed record AppAuthSession(
    AppAuthenticatedUser User,
    string AccessToken,
    string RefreshToken,
    DateTime AccessTokenExpiresUtc,
    DateTime RefreshTokenExpiresUtc);
