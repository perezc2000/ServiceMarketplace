using Microsoft.AspNetCore.Components;
using ServiceMarketplace.AppFoundation.Auth;

namespace ServiceMarketplace.Web.Admin.Components.Pages;

public partial class Bootstrap
{
    [SupplyParameterFromQuery]
    public string? Error { get; set; }

    private string DefaultIdempotencyKey { get; } = AppAuthApiClient.CreateIdempotencyKey("admin-web");

    private string? Message => Error == "bootstrap_failed"
        ? "Bootstrap could not be completed. Verify the secret and try again."
        : null;
}
