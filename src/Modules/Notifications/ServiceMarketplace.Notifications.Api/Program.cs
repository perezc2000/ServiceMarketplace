using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using ServiceMarketplace.Notifications.Application;
using ServiceMarketplace.Notifications.Infrastructure;
using ServiceMarketplace.Contracts.Foundation;
using ServiceMarketplace.ServiceDefaults.Authentication;
using ServiceMarketplace.ServiceDefaults.Hosting;
using ServiceMarketplace.SharedKernel.Configuration;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceMarketplaceApiDefaults("notifications-api");
var moduleApiOptions = builder.Services.BindModuleApiOptions(builder.Configuration, "notifications");
builder.Services.AddNotificationsApplication();
builder.Services.AddNotificationsInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseServiceMarketplaceApiDefaults();
app.MapGet(moduleApiOptions.BasePath + "/foundation", [Authorize(Policy = AuthorizationPolicies.AuthenticatedUser)] (IOptions<SecurityOptions> securityOptions) =>
    Results.Ok(new ModuleFoundationResponse(
        "Notifications",
        "ready",
        moduleApiOptions.BasePath,
        securityOptions.Value.AuthenticationScheme,
        AuthorizationPolicies.RequiredRoles[AuthorizationPolicies.AuthenticatedUser])));
app.MapDefaultEndpoints("notifications-api");

app.Run();

public partial class Program;
