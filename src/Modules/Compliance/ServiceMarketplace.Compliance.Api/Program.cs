using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using ServiceMarketplace.Compliance.Application;
using ServiceMarketplace.Compliance.Infrastructure;
using ServiceMarketplace.Contracts.Foundation;
using ServiceMarketplace.ServiceDefaults.Authentication;
using ServiceMarketplace.ServiceDefaults.Hosting;
using ServiceMarketplace.SharedKernel.Configuration;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceMarketplaceApiDefaults("compliance-api");
var moduleApiOptions = builder.Services.BindModuleApiOptions(builder.Configuration, "compliance");
builder.Services.AddComplianceApplication();
builder.Services.AddComplianceInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseServiceMarketplaceApiDefaults();
app.MapGet(moduleApiOptions.BasePath + "/foundation", [Authorize(Policy = AuthorizationPolicies.AdminAccess)] (IOptions<SecurityOptions> securityOptions) =>
    Results.Ok(new ModuleFoundationResponse(
        "Compliance",
        "ready",
        moduleApiOptions.BasePath,
        securityOptions.Value.AuthenticationScheme,
        AuthorizationPolicies.RequiredRoles[AuthorizationPolicies.AdminAccess])));
app.MapDefaultEndpoints("compliance-api");

app.Run();

public partial class Program;
