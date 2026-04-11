namespace ServiceMarketplace.SharedUI.Components.Feature.Marketplace;

public sealed class ServiceDiscoveryFilterModel
{
    public string Query { get; set; } = string.Empty;
    public string CategorySlug { get; set; } = string.Empty;
    public string CoverageZoneCode { get; set; } = string.Empty;
    public string MinimumPriceText { get; set; } = string.Empty;
    public string MaximumPriceText { get; set; } = string.Empty;
    public string MinimumRatingText { get; set; } = string.Empty;
    public string AvailabilityDayOfWeekText { get; set; } = string.Empty;
    public bool VerifiedOnly { get; set; }
    public bool InstantBookOnly { get; set; }
    public string SortBy { get; set; } = "price_asc";
}
