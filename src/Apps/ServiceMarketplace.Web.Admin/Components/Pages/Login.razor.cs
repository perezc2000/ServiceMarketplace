using Microsoft.AspNetCore.Components;
using ServiceMarketplace.AppFoundation.Auth;

namespace ServiceMarketplace.Web.Admin.Components.Pages;

public partial class Login
{
    [SupplyParameterFromQuery]
    public string? Error { get; set; }

    [SupplyParameterFromQuery]
    public int? Bootstrapped { get; set; }

    [SupplyParameterFromQuery]
    public string? ReturnUrl { get; set; }

    [SupplyParameterFromQuery(Name = "message")]
    public string? MessageQuery { get; set; }

    private string? ResolvedReturnUrl => AppAuthRouting.IsLocalReturnUrl(ReturnUrl) ? ReturnUrl : null;

    private string? Message => Bootstrapped == 1
        ? "Admin bootstrap succeeded. Sign in to continue."
        : !string.IsNullOrWhiteSpace(MessageQuery)
            ? MessageQuery
            : Error switch
            {
                "invalid_credentials" => "The email or password was not recognized.",
                "invalid_response" => "The sign-in service returned an unexpected response.",
                "insufficient_role" => "This account does not have admin access.",
                _ => null
            };
}
