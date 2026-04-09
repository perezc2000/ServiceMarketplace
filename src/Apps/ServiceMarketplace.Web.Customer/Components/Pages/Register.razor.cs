using Microsoft.AspNetCore.Components;
using ServiceMarketplace.AppFoundation.Auth;

namespace ServiceMarketplace.Web.Customer.Components.Pages;

public partial class Register
{
    [SupplyParameterFromQuery]
    public string? Error { get; set; }

    private string DefaultIdempotencyKey { get; } = AppAuthApiClient.CreateIdempotencyKey("customer-web");

    private string? Message => Error == "registration_failed"
        ? "Registration could not be completed. If you retry, the request remains safe."
        : null;
}
