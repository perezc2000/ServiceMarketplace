using Microsoft.AspNetCore.Components;
using ServiceMarketplace.AppFoundation.Auth;

namespace ServiceMarketplace.Web.Professional.Components.Pages;

public partial class Login
{
    [SupplyParameterFromQuery]
    public string? Error { get; set; }

    [SupplyParameterFromQuery]
    public int? Registered { get; set; }

    [SupplyParameterFromQuery]
    public string? ReturnUrl { get; set; }

    [SupplyParameterFromQuery(Name = "message")]
    public string? MessageQuery { get; set; }

    private string? ResolvedReturnUrl => AppAuthRouting.IsLocalReturnUrl(ReturnUrl) ? ReturnUrl : null;

    private string? Message => Registered == 1
        ? "Your provider account is ready. Sign in to continue."
        : !string.IsNullOrWhiteSpace(MessageQuery)
            ? MessageQuery
            : Error switch
            {
                "invalid_credentials" => "The email or password was not recognized.",
                "invalid_response" => "The sign-in service returned an unexpected response.",
                "insufficient_role" => "This account does not have professional access.",
                _ => null
            };
}
