using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Http;
using ServiceMarketplace.AppFoundation.Auth;

namespace ServiceMarketplace.ServiceDefaults.Authentication;

public sealed class WebCookieAuthenticationStateProvider(
    AppAuthSessionStore sessionStore,
    IHttpContextAccessor httpContextAccessor)
    : AuthenticationStateProvider, IDisposable
{
    private static readonly AuthenticationState AnonymousState = new(new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity()));

    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        if (sessionStore.Session is not null)
        {
            return Task.FromResult(new AuthenticationState(AppClaimsPrincipalFactory.Create(sessionStore.Session, "AppSession")));
        }

        var user = httpContextAccessor.HttpContext?.User;
        return Task.FromResult(user?.Identity?.IsAuthenticated == true
            ? new AuthenticationState(user)
            : AnonymousState);
    }

    public void NotifySessionChanged()
        => NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());

    public void Dispose()
    {
    }
}
