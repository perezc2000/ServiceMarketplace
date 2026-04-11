using System.Globalization;
using Microsoft.AspNetCore.Components;
using ServiceMarketplace.AppFoundation.Auth;
using ServiceMarketplace.Contracts.Marketplace;
using ServiceMarketplace.SharedUI.Components.Feature.Marketplace;

namespace ServiceMarketplace.Mobile.Customer.Components.Pages;

public partial class Discover
{
    [Inject] private AppAuthApiClient AuthApiClient { get; set; } = default!;
    [Inject] private NavigationManager NavigationManager { get; set; } = default!;

    protected bool IsLoaded { get; private set; }
    protected bool IsBusy { get; private set; }
    protected string? ErrorMessage { get; private set; }
    protected string? StatusMessage { get; private set; }
    protected int TotalCount { get; private set; }
    protected ServiceDiscoveryFilterModel Filter { get; } = new();
    protected List<ServiceCategoryResponse> Categories { get; } = [];
    protected List<ServiceOfferingSearchItemResponse> Results { get; } = [];

    protected override async Task OnInitializedAsync() => await LoadAsync();

    protected async Task SearchAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        StatusMessage = null;

        var result = await AuthApiClient.SearchMarketplaceOfferingsAsync(BuildRequest(), CancellationToken.None);
        if (result.IsFailure)
        {
            ErrorMessage = result.Error!.Message;
            IsBusy = false;
            return;
        }

        Results.Clear();
        Results.AddRange(result.Value!.Items);
        TotalCount = result.Value.TotalCount;
        StatusMessage = TotalCount == 0
            ? "No offerings matched the current search."
            : $"{TotalCount} offering(s) matched the current search.";
        IsBusy = false;
    }

    protected async Task ResetAsync()
    {
        Filter.Query = string.Empty;
        Filter.CategorySlug = string.Empty;
        Filter.CoverageZoneCode = string.Empty;
        Filter.MinimumPriceText = string.Empty;
        Filter.MaximumPriceText = string.Empty;
        Filter.MinimumRatingText = string.Empty;
        Filter.AvailabilityDayOfWeekText = string.Empty;
        Filter.VerifiedOnly = false;
        Filter.InstantBookOnly = false;
        Filter.SortBy = "price_asc";

        await SearchAsync();
    }

    protected Task OpenProviderProfile(string publicSlug)
    {
        NavigationManager.NavigateTo($"/providers/{Uri.EscapeDataString(publicSlug)}");
        return Task.CompletedTask;
    }

    private async Task LoadAsync()
    {
        var categoryResult = await AuthApiClient.ListMarketplaceCategoriesAsync(CancellationToken.None);
        if (categoryResult.IsFailure)
        {
            ErrorMessage = categoryResult.Error!.Message;
            IsLoaded = true;
            return;
        }

        Categories.Clear();
        Categories.AddRange(categoryResult.Value!);

        await SearchAsync();
        IsLoaded = true;
    }

    private SearchServiceOfferingsRequest BuildRequest()
        => new(
            Normalize(Filter.Query),
            Normalize(Filter.CategorySlug),
            Normalize(Filter.CoverageZoneCode),
            ParseNullableDecimal(Filter.MinimumPriceText),
            ParseNullableDecimal(Filter.MaximumPriceText),
            ParseNullableInt(Filter.AvailabilityDayOfWeekText),
            ParseNullableDecimal(Filter.MinimumRatingText),
            Filter.VerifiedOnly,
            Filter.InstantBookOnly,
            Filter.SortBy,
            0,
            24);

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static decimal? ParseNullableDecimal(string value) => decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var result) ? result : null;
    private static int? ParseNullableInt(string value) => int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) ? result : null;
}
