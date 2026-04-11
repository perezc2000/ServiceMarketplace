using Microsoft.AspNetCore.Components;
using ServiceMarketplace.AppFoundation.Auth;
using ServiceMarketplace.Contracts.Marketplace;

namespace ServiceMarketplace.Mobile.Customer.Components.Pages;

public partial class ProviderProfile
{
    [Inject] private AppAuthApiClient AuthApiClient { get; set; } = default!;

    [Parameter] public string PublicSlug { get; set; } = string.Empty;

    protected bool IsLoaded { get; private set; }
    protected string? ErrorMessage { get; private set; }
    protected string? StatusMessage { get; private set; }
    protected MarketplaceProviderPublicProfileResponse? Profile { get; private set; }

    protected override async Task OnParametersSetAsync() => await LoadAsync();

    private async Task LoadAsync()
    {
        ErrorMessage = null;
        StatusMessage = null;
        Profile = null;

        var result = await AuthApiClient.GetMarketplaceProviderPublicProfileAsync(PublicSlug, CancellationToken.None);
        if (result.IsFailure)
        {
            ErrorMessage = result.Error!.Message;
            IsLoaded = true;
            return;
        }

        Profile = result.Value!;
        StatusMessage = "Provider profile loaded.";
        IsLoaded = true;
    }
}
