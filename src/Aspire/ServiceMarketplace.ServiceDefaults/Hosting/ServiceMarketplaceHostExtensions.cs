using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ServiceMarketplace.ServiceDefaults.Authentication;
using ServiceMarketplace.ServiceDefaults.Middleware;
using ServiceMarketplace.SharedKernel.Configuration;
using ServiceMarketplace.SharedKernel.Security;

namespace ServiceMarketplace.ServiceDefaults.Hosting;

public static class ServiceMarketplaceHostExtensions
{
    public static WebApplicationBuilder AddServiceMarketplaceApiDefaults(this WebApplicationBuilder builder, string serviceName)
    {
        ConfigureSharedLogging(builder.Logging);
        builder.Services.AddSingleton(Options.Create(BindSecurityOptions(builder.Configuration)));
        builder.Services.AddProblemDetails();
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddScoped<ICurrentUserAccessor, HttpContextCurrentUserAccessor>();
        builder.Services.AddAuthentication(options =>
            {
                options.DefaultScheme = "ServiceMarketplaceApi";
                options.DefaultAuthenticateScheme = "ServiceMarketplaceApi";
                options.DefaultChallengeScheme = "ServiceMarketplaceApi";
            })
            .AddPolicyScheme("ServiceMarketplaceApi", "Service Marketplace API authentication", options =>
            {
                options.ForwardDefaultSelector = context =>
                {
                    var authorizationHeader = context.Request.Headers.Authorization.ToString();
                    return authorizationHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                        ? "AccessToken"
                        : "DevelopmentHeader";
                };
            })
            .AddScheme<AuthenticationSchemeOptions, AccessTokenAuthenticationHandler>("AccessToken", _ => { })
            .AddScheme<AuthenticationSchemeOptions, DevelopmentHeaderAuthenticationHandler>("DevelopmentHeader", _ => { });
        builder.Services.AddAuthorization(options =>
        {
            options.AddPolicy(AuthorizationPolicies.AuthenticatedUser, policy => policy.RequireAuthenticatedUser());
            options.AddPolicy(AuthorizationPolicies.AdminAccess, policy => policy.RequireRole(AuthorizationPolicies.RequiredRoles[AuthorizationPolicies.AdminAccess]));
            options.AddPolicy(AuthorizationPolicies.CustomerAccess, policy => policy.RequireRole(AuthorizationPolicies.RequiredRoles[AuthorizationPolicies.CustomerAccess]));
            options.AddPolicy(AuthorizationPolicies.ProfessionalAccess, policy => policy.RequireRole(AuthorizationPolicies.RequiredRoles[AuthorizationPolicies.ProfessionalAccess]));
        });
        builder.Services.AddHealthChecks().AddCheck("self", () => HealthCheckResult.Healthy($"{serviceName} is healthy."));
        return builder;
    }

    public static WebApplicationBuilder AddServiceMarketplaceWebDefaults(this WebApplicationBuilder builder, string serviceName)
    {
        ConfigureSharedLogging(builder.Logging);
        builder.Services.AddSingleton(Options.Create(BindSecurityOptions(builder.Configuration)));
        builder.Services.AddProblemDetails();
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddScoped<ICurrentUserAccessor, HttpContextCurrentUserAccessor>();
        var keyDirectory = new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath, ".service-marketplace-keys"));
        keyDirectory.Create();
        builder.Services.AddDataProtection()
            .SetApplicationName(serviceName)
            .PersistKeysToFileSystem(keyDirectory);
        builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.LoginPath = "/login";
                options.AccessDeniedPath = "/forbidden";
                options.SlidingExpiration = true;
                options.ExpireTimeSpan = TimeSpan.FromHours(8);
            });
        builder.Services.AddAuthorization(options =>
        {
            options.AddPolicy(AuthorizationPolicies.AuthenticatedUser, policy => policy.RequireAuthenticatedUser());
            options.AddPolicy(AuthorizationPolicies.AdminAccess, policy => policy.RequireRole(AuthorizationPolicies.RequiredRoles[AuthorizationPolicies.AdminAccess]));
            options.AddPolicy(AuthorizationPolicies.CustomerAccess, policy => policy.RequireRole(AuthorizationPolicies.RequiredRoles[AuthorizationPolicies.CustomerAccess]));
            options.AddPolicy(AuthorizationPolicies.ProfessionalAccess, policy => policy.RequireRole(AuthorizationPolicies.RequiredRoles[AuthorizationPolicies.ProfessionalAccess]));
        });
        builder.Services.AddHealthChecks().AddCheck("self", () => HealthCheckResult.Healthy($"{serviceName} is healthy."));
        return builder;
    }

    public static HostApplicationBuilder AddServiceMarketplaceWorkerDefaults(this HostApplicationBuilder builder)
    {
        ConfigureSharedLogging(builder.Logging);
        builder.Services.AddSingleton(Options.Create(BindSecurityOptions(builder.Configuration)));
        return builder;
    }

    public static WebApplication UseServiceMarketplaceApiDefaults(this WebApplication app)
    {
        app.UseExceptionHandler(errorApplication =>
        {
            errorApplication.Run(async context =>
            {
                var exceptionFeature = context.Features.Get<IExceptionHandlerFeature>();
                var logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("UnhandledException");
                if (exceptionFeature?.Error is not null)
                {
                    logger.LogError(exceptionFeature.Error, "Unhandled request failure.");
                }
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                context.Response.ContentType = "application/problem+json";
                await context.Response.WriteAsync(JsonSerializer.Serialize(new
                {
                    title = "Unhandled server error",
                    status = StatusCodes.Status500InternalServerError,
                    traceId = context.TraceIdentifier
                }));
            });
        });
        app.UseMiddleware<RequestLoggingMiddleware>();
        app.UseAuthentication();
        app.UseAuthorization();
        return app;
    }

    public static WebApplication UseServiceMarketplaceWebDefaults(this WebApplication app)
    {
        app.UseExceptionHandler();
        app.UseMiddleware<RequestLoggingMiddleware>();
        app.UseAuthentication();
        app.UseAuthorization();
        return app;
    }

    public static IEndpointRouteBuilder MapDefaultEndpoints(this IEndpointRouteBuilder endpoints, string serviceName)
    {
        endpoints.MapHealthChecks("/health");
        endpoints.MapHealthChecks("/ready");
        endpoints.MapGet("/_meta", () => Results.Ok(new { service = serviceName, status = "running" }));
        return endpoints;
    }

    public static ModuleApiOptions BindModuleApiOptions(this IServiceCollection services, IConfiguration configuration, string routeSegment)
    {
        var options = new ModuleApiOptions();
        configuration.GetSection("ModuleApi").Bind(options);
        if (string.IsNullOrWhiteSpace(options.BasePath))
        {
            options.BasePath = $"/api/{routeSegment}";
        }
        Validator.ValidateObject(options, new ValidationContext(options), true);
        services.AddSingleton(Options.Create(options));
        return options;
    }

    private static SecurityOptions BindSecurityOptions(IConfiguration configuration)
    {
        var options = new SecurityOptions();
        configuration.GetSection("Security").Bind(options);
        if (string.IsNullOrWhiteSpace(options.AuthenticationScheme))
        {
            options.AuthenticationScheme = "DevelopmentHeader";
        }
        return options;
    }

    private static void ConfigureSharedLogging(ILoggingBuilder loggingBuilder)
    {
        loggingBuilder.ClearProviders();
        loggingBuilder.AddJsonConsole(options =>
        {
            options.IncludeScopes = true;
            options.UseUtcTimestamp = true;
        });
        loggingBuilder.Configure(options =>
        {
            options.ActivityTrackingOptions = ActivityTrackingOptions.TraceId | ActivityTrackingOptions.SpanId | ActivityTrackingOptions.ParentId;
        });
    }
}
