namespace ServiceMarketplace.SharedUI.Components.Feature.ProviderOnboarding;

public sealed class ProviderOnboardingFormModel
{
    public string DisplayName { get; set; } = string.Empty;
    public string PublicSlug { get; set; } = string.Empty;
    public string PublicDisplayName { get; set; } = string.Empty;
    public string LegalBusinessName { get; set; } = string.Empty;
    public string TaxResidenceCountryCode { get; set; } = "US";
    public string BusinessType { get; set; } = "Individual";
    public string ServiceCategoryCodesCsv { get; set; } = string.Empty;
    public string PricingModel { get; set; } = "FixedQuote";
    public string StartingPriceAmountText { get; set; } = string.Empty;
    public string StartingPriceCurrency { get; set; } = "USD";
    public string PricingUnitLabel { get; set; } = "per visit";
    public string PayoutReadiness { get; set; } = "NotReady";
    public string CoverageZoneCode { get; set; } = string.Empty;
    public string CoverageZoneDisplayName { get; set; } = string.Empty;
    public string CoverageLatitudeText { get; set; } = "0";
    public string CoverageLongitudeText { get; set; } = "0";
    public string CoverageRadiusText { get; set; } = "10";
    public string AvailabilityDayOfWeek { get; set; } = DayOfWeek.Monday.ToString();
    public TimeOnly AvailabilityStartsAtValue { get; set; } = new(9, 0);
    public TimeOnly AvailabilityEndsAtValue { get; set; } = new(17, 0);
    public string PortfolioTitle { get; set; } = string.Empty;
    public string PortfolioSummary { get; set; } = string.Empty;
    public string DocumentType { get; set; } = "Identity";
    public string DocumentFileName { get; set; } = string.Empty;
    public string DocumentContentType { get; set; } = "application/pdf";
    public string DocumentStorageKey { get; set; } = string.Empty;
    public string DocumentContentLengthText { get; set; } = "1024";
}
