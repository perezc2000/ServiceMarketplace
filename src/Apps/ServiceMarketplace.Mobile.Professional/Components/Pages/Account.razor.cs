namespace ServiceMarketplace.Mobile.Professional.Components.Pages;

public partial class Account
{
    private async Task HandleLogoutAsync()
    {
        await SessionAuthService.LogoutAsync(CancellationToken.None);
        NavigationManager.NavigateTo("/", true);
    }
}
