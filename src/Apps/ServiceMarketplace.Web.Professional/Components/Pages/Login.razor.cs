using Microsoft.AspNetCore.Components;

namespace ServiceMarketplace.Web.Professional.Components.Pages;

public partial class Login
{
    [SupplyParameterFromQuery]
    public string? Error { get; set; }

    [SupplyParameterFromQuery]
    public int? Registered { get; set; }

    private string? Message => Registered == 1
        ? "Your provider account is ready. Sign in to continue."
        : Error switch
        {
            "invalid_credentials" => "The email or password was not recognized.",
            "invalid_response" => "The sign-in service returned an unexpected response.",
            "insufficient_role" => "This account does not have professional access.",
            _ => null
        };
}
