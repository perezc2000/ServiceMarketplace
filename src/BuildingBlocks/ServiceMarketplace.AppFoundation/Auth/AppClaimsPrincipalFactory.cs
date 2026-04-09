using System.Security.Claims;

namespace ServiceMarketplace.AppFoundation.Auth;

public static class AppClaimsPrincipalFactory
{
    public static ClaimsPrincipal Create(AppAuthSession session, string authenticationType)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, session.User.UserId),
            new(ClaimTypes.Name, session.User.DisplayName),
            new(ClaimTypes.Email, session.User.Email),
            new("sm_access_token", session.AccessToken),
            new("sm_refresh_token", session.RefreshToken),
            new("sm_email_verified", session.User.EmailVerified.ToString()),
            new("sm_customer_profile_id", session.User.CustomerProfileId ?? string.Empty),
            new("sm_provider_profile_id", session.User.ProviderProfileId ?? string.Empty),
            new("sm_public_slug", session.User.PublicSlug ?? string.Empty),
            new("sm_public_display_name", session.User.PublicDisplayName ?? string.Empty),
            new("sm_provider_visible", session.User.IsProviderVisible.ToString())
        };

        foreach (var role in session.User.Roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        foreach (var permission in session.User.Permissions)
        {
            claims.Add(new Claim("permissions", permission));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(claims, authenticationType));
    }
}
