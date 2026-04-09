using Microsoft.AspNetCore.Components;

namespace ServiceMarketplace.Web.Admin.Components.Pages;

public partial class Login
{
    [SupplyParameterFromQuery]
    public string? Error { get; set; }

    [SupplyParameterFromQuery]
    public int? Bootstrapped { get; set; }

    private string? Message => Bootstrapped == 1
        ? "Admin bootstrap succeeded. Sign in to continue."
        : Error switch
        {
            "invalid_credentials" => "The email or password was not recognized.",
            "invalid_response" => "The sign-in service returned an unexpected response.",
            "insufficient_role" => "This account does not have admin access.",
            _ => null
        };
}
