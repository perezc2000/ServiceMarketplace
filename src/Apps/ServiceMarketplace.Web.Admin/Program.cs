using ServiceMarketplace.AppFoundation.Auth;
using ServiceMarketplace.Contracts.Parties;
using ServiceMarketplace.Contracts.Security;
using ServiceMarketplace.ServiceDefaults.Authentication;
using ServiceMarketplace.ServiceDefaults.Hosting;
using ServiceMarketplace.SharedUI.Theme;
using ServiceMarketplace.Web.Admin.Components;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceMarketplaceWebDefaults("web-admin");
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

app.MapServiceMarketplaceWebLogin([SystemRoles.PlatformAdmin, SystemRoles.SupportAgent, SystemRoles.Moderator, SystemRoles.FinanceOperator], "/account");

app.MapPost("/auth/bootstrap/admin", async Task<IResult> (
    HttpContext httpContext,
    AppAuthApiClient authApiClient) =>
{
    var form = await httpContext.Request.ReadFormAsync(httpContext.RequestAborted);
    var result = await authApiClient.BootstrapAdminAsync(
        new BootstrapAdminRequest(
            form["email"].ToString(),
            form["password"].ToString(),
            form["displayName"].ToString(),
            form["bootstrapSecret"].ToString(),
            form["idempotencyKey"].ToString()),
        httpContext.RequestAborted);

    return result.IsSuccess
        ? Results.Redirect("/login?bootstrapped=1")
        : Results.Redirect($"/bootstrap?error={WebAuthEndpointExtensions.MapStandardMutationError(result.Error!.Code, "bootstrap_failed")}");
});

app.MapServiceMarketplaceWebLogout();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();
app.MapDefaultEndpoints("web-admin");

app.Run();
