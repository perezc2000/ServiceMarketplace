namespace ServiceMarketplace.SharedUI.Components.Feature.Marketplace;

public sealed class ProviderQuoteResponseEditorModel
{
    public string PriceEstimateText { get; set; } = string.Empty;
    public string Currency { get; set; } = "USD";
    public string TimelineStartsAtUtcText { get; set; } = string.Empty;
    public string TimelineEndsAtUtcText { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public bool VisitRequired { get; set; }
}
