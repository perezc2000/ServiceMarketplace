using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using ServiceMarketplace.Support.Application;
using ServiceMarketplace.Support.Infrastructure;
using ServiceMarketplace.Contracts.Foundation;
using ServiceMarketplace.ServiceDefaults.Authentication;
using ServiceMarketplace.ServiceDefaults.Hosting;
using ServiceMarketplace.SharedKernel.Configuration;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceMarketplaceApiDefaults("support-api");
var moduleApiOptions = builder.Services.BindModuleApiOptions(builder.Configuration, "support");
builder.Services.AddSupportApplication();
builder.Services.AddSupportInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseServiceMarketplaceApiDefaults();
app.MapGet(moduleApiOptions.BasePath + "/foundation", [Authorize(Policy = AuthorizationPolicies.AdminAccess)] (IOptions<SecurityOptions> securityOptions) =>
    Results.Ok(new ModuleFoundationResponse(
        "Support",
        "ready",
        moduleApiOptions.BasePath,
        securityOptions.Value.AuthenticationScheme,
        AuthorizationPolicies.RequiredRoles[AuthorizationPolicies.AdminAccess])));
app.MapDefaultEndpoints("support-api");

app.Run();

public partial class Program;
