using Microsoft.AspNetCore.Components.Authorization;

namespace ServiceMarketplace.AppFoundation.Auth;

public sealed class AppSessionAuthenticationStateProvider : AuthenticationStateProvider, IDisposable
{
    private readonly AppAuthSessionStore sessionStore;
    private static readonly AuthenticationState AnonymousState = new(new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity()));

    public AppSessionAuthenticationStateProvider(AppAuthSessionStore sessionStore)
    {
        this.sessionStore = sessionStore;
        sessionStore.SessionChanged += NotifySessionChanged;
    }

    public override Task<AuthenticationState> GetAuthenticationStateAsync()
        => Task.FromResult(sessionStore.Session is null
            ? AnonymousState
            : new AuthenticationState(AppClaimsPrincipalFactory.Create(sessionStore.Session, "AppSession")));

    public void NotifySessionChanged()
        => NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());

    public void Dispose()
        => sessionStore.SessionChanged -= NotifySessionChanged;
}
