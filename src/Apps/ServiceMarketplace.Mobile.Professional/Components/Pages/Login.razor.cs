using Microsoft.AspNetCore.Components;
using ServiceMarketplace.AppFoundation.Auth;
using ServiceMarketplace.Contracts.Identity;
using ServiceMarketplace.Contracts.Security;

namespace ServiceMarketplace.Mobile.Professional.Components.Pages;

public partial class Login
{
    private static readonly string[] AllowedRoles = [SystemRoles.Professional, SystemRoles.ProviderManager];

    [Inject] private AppSessionAuthService SessionAuthService { get; set; } = default!;
    [Inject] private AppAuthBootstrapService AuthBootstrapService { get; set; } = default!;
    [Inject] private NavigationManager NavigationManager { get; set; } = default!;

    [SupplyParameterFromQuery]
    public string? ReturnUrl { get; set; }

    [SupplyParameterFromQuery]
    public int? Registered { get; set; }

    [SupplyParameterFromQuery(Name = "message")]
    public string? MessageQuery { get; set; }

    private string email = string.Empty;
    private string password = string.Empty;
    private string? ErrorMessage;

    private AppAuthBootstrapSnapshot BootstrapSnapshot => AuthBootstrapService.CurrentSnapshot;

    private bool CanUseBiometric => BootstrapSnapshot.CanUseBiometric;

    private string KnownIdentity => !string.IsNullOrWhiteSpace(BootstrapSnapshot.KnownDisplayName)
        ? BootstrapSnapshot.KnownDisplayName!
        : BootstrapSnapshot.KnownEmail ?? "your workspace";

    private string? ResolvedReturnUrl => AppAuthRouting.IsLocalReturnUrl(ReturnUrl) ? ReturnUrl : null;

    private string? ResolvedMessage => !string.IsNullOrWhiteSpace(ErrorMessage)
        ? ErrorMessage
        : Registered == 1
            ? "Professional registration is ready. Sign in to continue."
            : !string.IsNullOrWhiteSpace(MessageQuery)
                ? MessageQuery
                : BootstrapSnapshot.Message;

    private async Task HandleSubmitAsync()
    {
        ErrorMessage = ValidateCredentials();
        if (!string.IsNullOrWhiteSpace(ErrorMessage))
        {
            return;
        }

        var result = await SessionAuthService.LoginAsync(
            new LoginRequest(email.Trim(), password),
            AllowedRoles,
            CancellationToken.None);

        if (result.IsFailure)
        {
            ErrorMessage = result.Error!.Message;
            return;
        }

        NavigateToResolvedDestination();
    }

    private async Task HandleBiometricAsync()
    {
        ErrorMessage = null;

        var snapshot = await AuthBootstrapService.ResumeWithBiometricAsync(AllowedRoles, CancellationToken.None);
        if (snapshot.State == AppAuthViewState.Authenticated)
        {
            NavigateToResolvedDestination();
            return;
        }

        ErrorMessage = snapshot.Message ?? "Biometric sign-in was not completed.";
    }

    private string? ValidateCredentials()
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return "Enter the email address for your professional account.";
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            return "Enter your password to continue.";
        }

        return null;
    }

    private void NavigateToResolvedDestination()
        => NavigationManager.NavigateTo(
            AppAuthRouting.ResolvePostAuthDestination(ResolvedReturnUrl, "/"),
            true);
}
