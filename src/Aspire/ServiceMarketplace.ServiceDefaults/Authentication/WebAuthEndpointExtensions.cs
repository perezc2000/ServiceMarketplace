using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ServiceMarketplace.AppFoundation.Auth;
using ServiceMarketplace.Contracts.Identity;

namespace ServiceMarketplace.ServiceDefaults.Authentication;

public static class WebAuthEndpointExtensions
{
    public static IServiceCollection AddServiceMarketplaceWebAppAuth(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddAppAuthFoundation(configuration.GetSection("Apis"));
        services.AddCascadingAuthenticationState();
        services.AddScoped<WebCookieSessionService>();
        return services;
    }

    public static IEndpointRouteBuilder MapServiceMarketplaceWebLogin(
        this IEndpointRouteBuilder endpoints,
        IReadOnlyCollection<string> allowedRoles,
        string successRedirect)
    {
        endpoints.MapPost("/auth/login", async Task<IResult> (
            HttpContext httpContext,
            AppAuthApiClient authApiClient,
            WebCookieSessionService cookieSessionService) =>
        {
            var form = await httpContext.Request.ReadFormAsync(httpContext.RequestAborted);
            var result = await authApiClient.LoginAsync(
                new LoginRequest(form["email"].ToString(), form["password"].ToString()),
                allowedRoles,
                httpContext.RequestAborted);

            if (result.IsFailure)
            {
                return Results.Redirect($"/login?error={MapStandardLoginError(result.Error!.Code)}");
            }

            await cookieSessionService.SignInAsync(httpContext, result.Value!);
            return Results.Redirect(successRedirect);
        });

        return endpoints;
    }

    public static IEndpointRouteBuilder MapServiceMarketplaceWebLogout(this IEndpointRouteBuilder endpoints, string redirectPath = "/")
    {
        endpoints.MapPost("/auth/logout", async Task<IResult> (
            HttpContext httpContext,
            AppAuthApiClient authApiClient,
            WebCookieSessionService cookieSessionService) =>
        {
            var refreshToken = httpContext.User.FindFirst("sm_refresh_token")?.Value;
            if (!string.IsNullOrWhiteSpace(refreshToken))
            {
                await authApiClient.LogoutAsync(refreshToken, httpContext.RequestAborted);
            }

            await cookieSessionService.SignOutAsync(httpContext);
            return Results.Redirect(redirectPath);
        });

        return endpoints;
    }

    public static string MapStandardLoginError(string errorCode)
        => errorCode switch
        {
            "identity.login.invalid" => "invalid_credentials",
            "app.auth.invalid_response" => "invalid_response",
            "app.auth.insufficient_role" => "insufficient_role",
            _ => "invalid_credentials"
        };

    public static string MapStandardMutationError(string errorCode, string defaultCode)
        => errorCode switch
        {
            "parties.idempotency.conflict" => "idempotency_conflict",
            "parties.idempotency.in_progress" => "idempotency_in_progress",
            _ => defaultCode
        };
}
