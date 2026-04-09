using ServiceMarketplace.Contracts.Identity;
using ServiceMarketplace.Contracts.Security;

namespace ServiceMarketplace.Mobile.Professional.Components.Pages;

public partial class Login
{
    private static readonly string[] AllowedRoles = [SystemRoles.Professional, SystemRoles.ProviderManager];

    private string identityBaseUrl = string.Empty;
    private string partiesBaseUrl = string.Empty;
    private string email = string.Empty;
    private string password = string.Empty;
    private string? ErrorMessage;

    protected override void OnInitialized()
    {
        identityBaseUrl = string.IsNullOrWhiteSpace(SessionStore.IdentityBaseUrl)
            ? AuthApiClient.GetConfiguredIdentityBaseUrl()
            : SessionStore.IdentityBaseUrl;
        partiesBaseUrl = string.IsNullOrWhiteSpace(SessionStore.PartiesBaseUrl)
            ? AuthApiClient.GetConfiguredPartiesBaseUrl()
            : SessionStore.PartiesBaseUrl;
    }

    private async Task HandleSubmitAsync()
    {
        var result = await SessionAuthService.LoginAsync(
            new LoginRequest(email, password),
            AllowedRoles,
            CancellationToken.None,
            identityBaseUrl,
            partiesBaseUrl);

        if (result.IsFailure)
        {
            ErrorMessage = result.Error!.Message;
            return;
        }

        NavigationManager.NavigateTo("/account", true);
    }
}
