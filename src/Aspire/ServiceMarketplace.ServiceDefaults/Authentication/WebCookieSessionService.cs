using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using ServiceMarketplace.AppFoundation.Auth;

namespace ServiceMarketplace.ServiceDefaults.Authentication;

public sealed class WebCookieSessionService
{
    public Task SignInAsync(HttpContext httpContext, AppAuthSession session)
        => httpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            AppClaimsPrincipalFactory.Create(session, CookieAuthenticationDefaults.AuthenticationScheme));

    public Task SignOutAsync(HttpContext httpContext)
        => httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
}
