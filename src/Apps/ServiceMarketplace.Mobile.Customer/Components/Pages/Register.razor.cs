using Microsoft.AspNetCore.Components;
using ServiceMarketplace.AppFoundation.Auth;
using ServiceMarketplace.Contracts.Parties;

namespace ServiceMarketplace.Mobile.Customer.Components.Pages;

public partial class Register
{
    [Inject] private AppAuthApiClient AuthApiClient { get; set; } = default!;
    [Inject] private NavigationManager NavigationManager { get; set; } = default!;

    [SupplyParameterFromQuery]
    public string? Error { get; set; }

    private string displayName = string.Empty;
    private string email = string.Empty;
    private string password = string.Empty;
    private string? ErrorMessage;
    private string DefaultIdempotencyKey { get; } = AppAuthApiClient.CreateIdempotencyKey("customer-mobile");

    private string? Message => !string.IsNullOrWhiteSpace(ErrorMessage)
        ? ErrorMessage
        : Error == "registration_failed"
            ? "Registration could not be completed. If you retry, the request remains safe."
            : null;

    private async Task HandleSubmitAsync()
    {
        ErrorMessage = Validate();
        if (!string.IsNullOrWhiteSpace(ErrorMessage))
        {
            return;
        }

        var result = await AuthApiClient.RegisterCustomerAsync(
            new RegisterCustomerRequest(
                email.Trim(),
                password,
                displayName.Trim(),
                DefaultIdempotencyKey),
            CancellationToken.None);

        if (result.IsFailure)
        {
            ErrorMessage = "Registration could not be completed. If you retry, the request remains safe.";
            return;
        }

        NavigationManager.NavigateTo("/login?registered=1", true);
    }

    private string? Validate()
    {
        if (string.IsNullOrWhiteSpace(displayName))
        {
            return "Enter a display name for your customer account.";
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            return "Enter the email address for your customer account.";
        }

        if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
        {
            return "Create a password with at least 8 characters.";
        }

        return null;
    }
}
