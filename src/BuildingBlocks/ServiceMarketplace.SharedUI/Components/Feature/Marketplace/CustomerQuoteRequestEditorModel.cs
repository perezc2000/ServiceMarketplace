namespace ServiceMarketplace.SharedUI.Components.Feature.Marketplace;

public sealed class CustomerQuoteRequestEditorModel
{
    public string CategoryId { get; set; } = string.Empty;
    public string OfferingId { get; set; } = string.Empty;
    public string CoverageZoneCode { get; set; } = string.Empty;
    public string PreferredStartsAtUtcText { get; set; } = string.Empty;
    public string PreferredEndsAtUtcText { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Urgency { get; set; } = "Standard";
    public string BudgetMinText { get; set; } = string.Empty;
    public string BudgetMaxText { get; set; } = string.Empty;
    public string Currency { get; set; } = "USD";
    public string RequestedProviderIdsCsv { get; set; } = string.Empty;
    public string AttachmentStorageKeysCsv { get; set; } = string.Empty;
}
