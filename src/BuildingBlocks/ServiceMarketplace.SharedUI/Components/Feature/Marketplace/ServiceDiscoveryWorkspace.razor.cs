using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ServiceMarketplace.Contracts.Marketplace;
using ServiceMarketplace.SharedUI.Components.Feature.Search;
using ServiceMarketplace.SharedUI.Components.Feedback;
using ServiceMarketplace.SharedUI.Components.Primitives;

namespace ServiceMarketplace.SharedUI.Components.Feature.Marketplace;

public partial class ServiceDiscoveryWorkspace : ComponentBase
{
    [Parameter] public bool IsLoaded { get; set; }
    [Parameter] public bool IsBusy { get; set; }
    [Parameter] public string? ErrorMessage { get; set; }
    [Parameter] public string? StatusMessage { get; set; }
    [Parameter] public string LoadingText { get; set; } = "Loading marketplace discovery...";
    [Parameter] public string EmptyMessage { get; set; } = "No providers matched the current filters.";
    [Parameter] public string Title { get; set; } = "Discover services";
    [Parameter] public string Description { get; set; } = "Browse active provider offerings by category, zone, trust state, price, and availability.";
    [Parameter] public string PrimaryActionText { get; set; } = "Search offerings";
    [Parameter] public string SecondaryActionText { get; set; } = "Reset filters";
    [Parameter, EditorRequired] public ServiceDiscoveryFilterModel Filter { get; set; } = new();
    [Parameter] public IReadOnlyList<ServiceCategoryResponse> Categories { get; set; } = Array.Empty<ServiceCategoryResponse>();
    [Parameter] public IReadOnlyList<ServiceOfferingSearchItemResponse> Results { get; set; } = Array.Empty<ServiceOfferingSearchItemResponse>();
    [Parameter] public int TotalCount { get; set; }
    [Parameter] public EventCallback OnSearch { get; set; }
    [Parameter] public EventCallback OnReset { get; set; }
    [Parameter] public EventCallback<string> OnOpenProvider { get; set; }

    internal IReadOnlyList<DayOption> DayOptions { get; } =
    [
        new(string.Empty, "Any day"),
        new(((int)DayOfWeek.Sunday).ToString(), "Sunday"),
        new(((int)DayOfWeek.Monday).ToString(), "Monday"),
        new(((int)DayOfWeek.Tuesday).ToString(), "Tuesday"),
        new(((int)DayOfWeek.Wednesday).ToString(), "Wednesday"),
        new(((int)DayOfWeek.Thursday).ToString(), "Thursday"),
        new(((int)DayOfWeek.Friday).ToString(), "Friday"),
        new(((int)DayOfWeek.Saturday).ToString(), "Saturday")
    ];

    internal string BuildResultsDescription()
        => TotalCount > 0 ? $"{TotalCount} active offerings matched the current discovery query." : "Active provider offerings appear here once the current query completes.";

    internal string BuildPriceLabel(ServiceOfferingSearchItemResponse item)
        => item.PricingModel switch
        {
            "Fixed" or "Hourly" when item.BasePrice.HasValue => $"{item.BasePrice.Value:0.##} {item.Currency}",
            "Range" when item.MinPrice.HasValue && item.MaxPrice.HasValue => $"{item.MinPrice.Value:0.##} - {item.MaxPrice.Value:0.##} {item.Currency}",
            "CustomQuote" => "Custom quote",
            _ => "Pricing on request"
        };

    internal string BuildCoverageLabel(ServiceOfferingSearchItemResponse item)
        => item.CoverageZoneDisplayNames.Length > 0
            ? string.Join(", ", item.CoverageZoneDisplayNames)
            : "Coverage details pending";

    internal string BuildRatingLabel(ServiceOfferingSearchItemResponse item)
        => item.AverageRating.HasValue
            ? $"{item.AverageRating.Value:0.0} stars from {item.TotalReviews} reviews"
            : "Ratings will appear here";

    internal void SetQuery(string value) => Filter.Query = value;
    internal void SetCoverageZoneCode(string value) => Filter.CoverageZoneCode = value;
    internal void SetMinimumPrice(string value) => Filter.MinimumPriceText = value;
    internal void SetMaximumPrice(string value) => Filter.MaximumPriceText = value;
    internal void SetMinimumRating(string value) => Filter.MinimumRatingText = value;
    internal void SetCategory(string value) => Filter.CategorySlug = value;
    internal void SetAvailability(string value) => Filter.AvailabilityDayOfWeekText = value;
    internal void SetSort(string value) => Filter.SortBy = string.IsNullOrWhiteSpace(value) ? "price_asc" : value;
    internal void SetVerifiedOnly(bool value) => Filter.VerifiedOnly = value;
    internal void SetInstantBookOnly(bool value) => Filter.InstantBookOnly = value;

    private Task HandleSearch(MouseEventArgs _) => OnSearch.InvokeAsync();
    private Task HandleReset(MouseEventArgs _) => OnReset.InvokeAsync();
    private Task HandleOpenProvider(string publicSlug, MouseEventArgs _) => OnOpenProvider.InvokeAsync(publicSlug);
    private void HandleCategoryChanged(ChangeEventArgs args) => SetCategory(args.Value?.ToString() ?? string.Empty);
    private void HandleAvailabilityChanged(ChangeEventArgs args) => SetAvailability(args.Value?.ToString() ?? string.Empty);
    private void HandleSortChanged(ChangeEventArgs args) => SetSort(args.Value?.ToString() ?? string.Empty);
    private void HandleVerifiedOnlyChanged(ChangeEventArgs args) => SetVerifiedOnly(args.Value is bool checkedValue && checkedValue);
    private void HandleInstantBookOnlyChanged(ChangeEventArgs args) => SetInstantBookOnly(args.Value is bool checkedValue && checkedValue);

    internal Task TriggerSearchAsync() => OnSearch.InvokeAsync();
    internal Task TriggerResetAsync() => OnReset.InvokeAsync();
    internal Task TriggerOpenProviderAsync(string publicSlug) => OnOpenProvider.InvokeAsync(publicSlug);

    internal sealed record DayOption(string Value, string Label);
}
