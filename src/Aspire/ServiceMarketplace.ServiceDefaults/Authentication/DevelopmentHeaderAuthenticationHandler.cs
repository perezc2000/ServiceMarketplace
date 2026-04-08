using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ServiceMarketplace.Contracts.Security;
using ServiceMarketplace.SharedKernel.Configuration;

namespace ServiceMarketplace.ServiceDefaults.Authentication;

public sealed class DevelopmentHeaderAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IOptions<SecurityOptions> securityOptions)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var userId = Request.Headers["X-ServiceMarketplace-UserId"].FirstOrDefault() ?? "development-user";
        var role = Request.Headers["X-ServiceMarketplace-Role"].FirstOrDefault() ?? SystemRoles.PlatformAdmin;
        var permissions = Request.Headers["X-ServiceMarketplace-Permissions"].FirstOrDefault() ?? SystemPermissions.AccessAdminSurface;

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId),
            new(ClaimTypes.Name, userId),
            new(ClaimTypes.Role, role),
            new("permissions", permissions),
            new("email_verified", bool.TrueString),
            new("phone_verified", bool.TrueString)
        };

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, securityOptions.Value.AuthenticationScheme));
        var ticket = new AuthenticationTicket(principal, securityOptions.Value.AuthenticationScheme);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
