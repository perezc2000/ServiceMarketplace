using ServiceMarketplace.AppFoundation.Auth;
using ServiceMarketplace.Contracts.Parties;
using ServiceMarketplace.Contracts.Security;
using ServiceMarketplace.ServiceDefaults.Authentication;
using ServiceMarketplace.ServiceDefaults.Hosting;
using ServiceMarketplace.SharedUI.Theme;
using ServiceMarketplace.Web.Professional.Components;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceMarketplaceWebDefaults("web-professional");
builder.Services.AddServiceMarketplaceWebAppAuth(builder.Configuration);
var syncfusionLicense = builder.Services.AddServiceMarketplaceSharedUi(builder.Configuration, builder.Environment.EnvironmentName);
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseAntiforgery();
app.UseServiceMarketplaceWebDefaults();

if (!syncfusionLicense.IsRegistered)
{
    app.Logger.LogWarning("{Message}", syncfusionLicense.Message);
}

app.MapServiceMarketplaceWebLogin([SystemRoles.Professional, SystemRoles.ProviderManager, SystemRoles.PlatformAdmin], "/");

app.MapPost("/auth/register/provider", async Task<IResult> (
    HttpContext httpContext,
    AppAuthApiClient authApiClient) =>
{
    var form = await httpContext.Request.ReadFormAsync(httpContext.RequestAborted);
    var result = await authApiClient.RegisterProviderAsync(
        new RegisterProviderRequest(
            form["email"].ToString(),
            form["password"].ToString(),
            form["displayName"].ToString(),
            form["publicSlug"].ToString(),
            form["publicDisplayName"].ToString(),
            form["legalBusinessName"].ToString(),
            form["taxResidenceCountryCode"].ToString(),
            form["businessType"].ToString(),
            form["idempotencyKey"].ToString()),
        httpContext.RequestAborted);

    return result.IsSuccess
        ? Results.Redirect("/login?registered=1")
        : Results.Redirect($"/register?error={WebAuthEndpointExtensions.MapStandardMutationError(result.Error!.Code, "registration_failed")}");
});

app.MapServiceMarketplaceWebLogout();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();
app.MapDefaultEndpoints("web-professional");

app.Run();
