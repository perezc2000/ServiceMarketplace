using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using ServiceMarketplace.Messaging.Application;
using ServiceMarketplace.Messaging.Infrastructure;
using ServiceMarketplace.Contracts.Foundation;
using ServiceMarketplace.ServiceDefaults.Authentication;
using ServiceMarketplace.ServiceDefaults.Hosting;
using ServiceMarketplace.SharedKernel.Configuration;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceMarketplaceApiDefaults("messaging-api");
var moduleApiOptions = builder.Services.BindModuleApiOptions(builder.Configuration, "messaging");
builder.Services.AddMessagingApplication();
builder.Services.AddMessagingInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseServiceMarketplaceApiDefaults();
app.MapGet(moduleApiOptions.BasePath + "/foundation", [Authorize(Policy = AuthorizationPolicies.AuthenticatedUser)] (IOptions<SecurityOptions> securityOptions) =>
    Results.Ok(new ModuleFoundationResponse(
        "Messaging",
        "ready",
        moduleApiOptions.BasePath,
        securityOptions.Value.AuthenticationScheme,
        AuthorizationPolicies.RequiredRoles[AuthorizationPolicies.AuthenticatedUser])));
app.MapDefaultEndpoints("messaging-api");

app.Run();

public partial class Program;
