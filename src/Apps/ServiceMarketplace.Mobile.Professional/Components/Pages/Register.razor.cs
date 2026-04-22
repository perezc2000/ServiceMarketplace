using Microsoft.AspNetCore.Components;
using ServiceMarketplace.AppFoundation.Auth;
using ServiceMarketplace.Contracts.Parties;

namespace ServiceMarketplace.Mobile.Professional.Components.Pages;

public partial class Register
{
    [Inject] private AppAuthApiClient AuthApiClient { get; set; } = default!;
    [Inject] private NavigationManager NavigationManager { get; set; } = default!;

    [SupplyParameterFromQuery]
    public string? Error { get; set; }

    private string displayName = string.Empty;
    private string email = string.Empty;
    private string password = string.Empty;
    private string publicSlug = string.Empty;
    private string publicDisplayName = string.Empty;
    private string legalBusinessName = string.Empty;
    private string taxResidenceCountryCode = "US";
    private string businessType = "Individual";
    private string? ErrorMessage;
    private string DefaultIdempotencyKey { get; } = AppAuthApiClient.CreateIdempotencyKey("professional-mobile");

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

        var result = await AuthApiClient.RegisterProviderAsync(
            new RegisterProviderRequest(
                email.Trim(),
                password,
                displayName.Trim(),
                publicSlug.Trim(),
                publicDisplayName.Trim(),
                legalBusinessName.Trim(),
                taxResidenceCountryCode.Trim().ToUpperInvariant(),
                businessType.Trim(),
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
            return "Enter a display name for your professional account.";
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            return "Enter the email address for your professional account.";
        }

        if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
        {
            return "Create a password with at least 8 characters.";
        }

        if (string.IsNullOrWhiteSpace(publicSlug))
        {
            return "Enter the public slug customers will use to find you.";
        }

        if (string.IsNullOrWhiteSpace(publicDisplayName))
        {
            return "Enter the public display name for your professional profile.";
        }

        if (string.IsNullOrWhiteSpace(legalBusinessName))
        {
            return "Enter the legal business name for your professional account.";
        }

        if (string.IsNullOrWhiteSpace(taxResidenceCountryCode))
        {
            return "Enter the tax residence country code.";
        }

        if (string.IsNullOrWhiteSpace(businessType))
        {
            return "Enter the business type for your professional account.";
        }

        return null;
    }
}
