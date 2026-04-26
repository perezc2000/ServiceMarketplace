using Microsoft.AspNetCore.Components;
using ServiceMarketplace.Contracts.Marketplace;
using ServiceMarketplace.SharedUI.Components.Feedback;
using ServiceMarketplace.SharedUI.Components.Inputs;
using ServiceMarketplace.SharedUI.Components.Primitives;

namespace ServiceMarketplace.SharedUI.Components.Feature.Marketplace;

public partial class ProviderOfferingsWorkspace : ComponentBase
{
    [Parameter] public bool IsLoaded { get; set; }
    [Parameter] public bool IsBusy { get; set; }
    [Parameter] public string? ErrorMessage { get; set; }
    [Parameter] public string? StatusMessage { get; set; }
    [Parameter] public string LoadingText { get; set; } = "Loading provider offerings...";
    [Parameter] public string Title { get; set; } = "Provider offerings";
    [Parameter] public string Description { get; set; } = "Manage the public marketplace services that can appear in provider discovery.";
    [Parameter, EditorRequired] public ProviderOfferingEditorModel Editor { get; set; } = new();
    [Parameter] public IReadOnlyList<ServiceCategoryResponse> Categories { get; set; } = Array.Empty<ServiceCategoryResponse>();
    [Parameter] public IReadOnlyList<ProviderOfferingSummaryResponse> Offerings { get; set; } = Array.Empty<ProviderOfferingSummaryResponse>();
    [Parameter] public EventCallback<string> OnSelectOffering { get; set; }
    [Parameter] public EventCallback OnSave { get; set; }
    [Parameter] public EventCallback OnReset { get; set; }
    [Parameter] public EventCallback<OfferingStatusActionRequest> OnStatusChange { get; set; }

    internal string EditorTitle => string.IsNullOrWhiteSpace(Editor.Id) ? "Create offering" : "Edit offering";
    internal IReadOnlyList<SelectInputOption> ActiveCategoryOptions
        => Categories.Where(category => category.IsActive)
            .Select(category => new SelectInputOption(category.Id, category.Name))
            .ToArray();
    internal IReadOnlyList<SelectInputOption> PricingModelOptions { get; } =
    [
        new("Fixed", "Fixed"),
        new("Range", "Range"),
        new("Hourly", "Hourly"),
        new("CustomQuote", "Custom quote")
    ];
    internal IReadOnlyList<SelectInputOption> ZoneModeOptions { get; } =
    [
        new("ProviderCoverage", "Provider coverage"),
        new("OfferingSpecific", "Offering-specific zone")
    ];
    internal IReadOnlyList<SelectInputOption> AvailabilityModeOptions { get; } =
    [
        new("ProviderAvailability", "Provider availability"),
        new("RequestRequired", "Request required")
    ];

    internal string BuildPriceLabel(ProviderOfferingSummaryResponse offering)
        => offering.PricingModel switch
        {
            "Fixed" or "Hourly" when offering.BasePrice.HasValue => $"{offering.BasePrice.Value:0.##} {offering.Currency}",
            "Range" when offering.MinPrice.HasValue && offering.MaxPrice.HasValue => $"{offering.MinPrice.Value:0.##} - {offering.MaxPrice.Value:0.##} {offering.Currency}",
            "CustomQuote" => "Custom quote",
            _ => "Pricing on request"
        };

    internal StatusBadgeTone ResolveStatusTone(string status)
        => status.Trim().ToLowerInvariant() switch
        {
            "active" => StatusBadgeTone.Success,
            "inactive" => StatusBadgeTone.Warning,
            "archived" => StatusBadgeTone.Neutral,
            _ => StatusBadgeTone.Info
        };

    internal void SetCategoryId(string value) => Editor.CategoryId = value;
    internal void SetTitle(string value) => Editor.Title = value;
    internal void SetPricingModel(string value) => Editor.PricingModel = value;
    internal void SetCurrency(string value) => Editor.Currency = value;
    internal void SetBasePrice(string value) => Editor.BasePriceText = value;
    internal void SetMinPrice(string value) => Editor.MinPriceText = value;
    internal void SetMaxPrice(string value) => Editor.MaxPriceText = value;
    internal void SetDuration(string value) => Editor.EstimatedDurationMinutesText = value;
    internal void SetZoneMode(string value) => Editor.ZoneApplicabilityMode = value;
    internal void SetAvailabilityMode(string value) => Editor.AvailabilityApplicabilityMode = value;
    internal void SetSearchTags(string value) => Editor.SearchTagsCsv = value;
    internal void SetDescription(string value) => Editor.Description = value;
    internal void SetInstantBookEligible(bool value) => Editor.InstantBookEligible = value;
    internal void SetQuoteRequired(bool value) => Editor.QuoteRequired = value;

    internal Task TriggerSelectOfferingAsync(string offeringId) => OnSelectOffering.InvokeAsync(offeringId);
    internal Task TriggerSaveAsync() => OnSave.InvokeAsync();
    internal Task TriggerResetAsync() => OnReset.InvokeAsync();
    internal Task TriggerStatusChangeAsync(string offeringId, string status)
        => OnStatusChange.InvokeAsync(new OfferingStatusActionRequest(offeringId, status));
}
