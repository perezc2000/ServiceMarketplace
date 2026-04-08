using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using ServiceMarketplace.Intelligence.Application;
using ServiceMarketplace.Intelligence.Infrastructure;
using ServiceMarketplace.Contracts.Foundation;
using ServiceMarketplace.ServiceDefaults.Authentication;
using ServiceMarketplace.ServiceDefaults.Hosting;
using ServiceMarketplace.SharedKernel.Configuration;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceMarketplaceApiDefaults("intelligence-api");
var moduleApiOptions = builder.Services.BindModuleApiOptions(builder.Configuration, "intelligence");
builder.Services.AddIntelligenceApplication();
builder.Services.AddIntelligenceInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseServiceMarketplaceApiDefaults();
app.MapGet(moduleApiOptions.BasePath + "/foundation", [Authorize(Policy = AuthorizationPolicies.AdminAccess)] (IOptions<SecurityOptions> securityOptions) =>
    Results.Ok(new ModuleFoundationResponse(
        "Intelligence",
        "ready",
        moduleApiOptions.BasePath,
        securityOptions.Value.AuthenticationScheme,
        AuthorizationPolicies.RequiredRoles[AuthorizationPolicies.AdminAccess])));
app.MapDefaultEndpoints("intelligence-api");

app.Run();

public partial class Program;
