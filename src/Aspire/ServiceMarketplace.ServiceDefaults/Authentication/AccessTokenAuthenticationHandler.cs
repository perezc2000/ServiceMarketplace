using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ServiceMarketplace.SharedKernel.Security;

namespace ServiceMarketplace.ServiceDefaults.Authentication;

public sealed class AccessTokenAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IServiceProvider serviceProvider)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var accessTokenAuthenticator = serviceProvider.GetService<IAccessTokenAuthenticator>();
        if (accessTokenAuthenticator is null)
        {
            return AuthenticateResult.NoResult();
        }

        var header = Request.Headers.Authorization.ToString();
        if (!header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return AuthenticateResult.NoResult();
        }

        var token = header["Bearer ".Length..].Trim();
        if (string.IsNullOrWhiteSpace(token))
        {
            return AuthenticateResult.Fail("Missing bearer token.");
        }

        var currentUser = await accessTokenAuthenticator.AuthenticateAsync(token, Context.RequestAborted);
        if (currentUser is null || !currentUser.IsAuthenticated || string.IsNullOrWhiteSpace(currentUser.UserId))
        {
            return AuthenticateResult.Fail("Invalid or expired access token.");
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, currentUser.UserId),
            new(ClaimTypes.Name, currentUser.Name ?? currentUser.UserId)
        };

        foreach (var role in currentUser.Roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        foreach (var permission in currentUser.Permissions)
        {
            claims.Add(new Claim("permissions", permission));
        }

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme.Name));
        return AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name));
    }
}
