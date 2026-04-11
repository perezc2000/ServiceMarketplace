namespace ServiceMarketplace.SharedUI.Components.Feature.Marketplace;

public sealed class ProviderOfferingEditorModel
{
    public string Id { get; set; } = string.Empty;
    public string CategoryId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string PricingModel { get; set; } = "Fixed";
    public string BasePriceText { get; set; } = string.Empty;
    public string MinPriceText { get; set; } = string.Empty;
    public string MaxPriceText { get; set; } = string.Empty;
    public string Currency { get; set; } = "USD";
    public string EstimatedDurationMinutesText { get; set; } = string.Empty;
    public string ZoneApplicabilityMode { get; set; } = "ProviderCoverage";
    public string AvailabilityApplicabilityMode { get; set; } = "ProviderAvailability";
    public bool InstantBookEligible { get; set; }
    public bool QuoteRequired { get; set; }
    public string SearchTagsCsv { get; set; } = string.Empty;
}
