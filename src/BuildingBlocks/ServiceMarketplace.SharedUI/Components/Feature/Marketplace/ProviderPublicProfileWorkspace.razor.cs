using Microsoft.AspNetCore.Components;
using ServiceMarketplace.Contracts.Marketplace;
using ServiceMarketplace.SharedUI.Components.Feedback;
using ServiceMarketplace.SharedUI.Components.Data;
using ServiceMarketplace.SharedUI.Components.Primitives;

namespace ServiceMarketplace.SharedUI.Components.Feature.Marketplace;

public partial class ProviderPublicProfileWorkspace : ComponentBase
{
    [Parameter] public bool IsLoaded { get; set; }
    [Parameter] public string? ErrorMessage { get; set; }
    [Parameter] public string? StatusMessage { get; set; }
    [Parameter] public string LoadingText { get; set; } = "Loading provider public profile...";
    [Parameter] public MarketplaceProviderPublicProfileResponse? Profile { get; set; }

    internal string BuildPriceLabel(ProviderOfferingSummaryResponse offering)
        => offering.PricingModel switch
        {
            "Fixed" or "Hourly" when offering.BasePrice.HasValue => $"{offering.BasePrice.Value:0.##} {offering.Currency}",
            "Range" when offering.MinPrice.HasValue && offering.MaxPrice.HasValue => $"{offering.MinPrice.Value:0.##} - {offering.MaxPrice.Value:0.##} {offering.Currency}",
            "CustomQuote" => "Custom quote",
            _ => "Pricing on request"
        };

    internal string BuildDurationLabel(ProviderOfferingSummaryResponse offering)
        => offering.EstimatedDurationMinutes.HasValue
            ? $"{offering.EstimatedDurationMinutes.Value} minutes"
            : "Duration on request";

    internal string BuildAverageResponseLabel()
        => Profile?.AverageResponseMinutes is int averageResponse
            ? $"{averageResponse} minutes"
            : "Response timing pending";

    internal string BuildResponseRateLabel()
        => Profile?.ResponseRatePercent is int responseRate
            ? $"{responseRate}%"
            : "Response rate pending";

    internal string BuildAverageRatingLabel()
        => Profile?.AverageRating is decimal averageRating
            ? $"{averageRating:0.0} stars"
            : "Ratings pending";

    internal IReadOnlyList<ChartDatum> RatingDistribution
        => Profile?.AverageRating is decimal averageRating
            ? [new("Average", averageRating), new("Reviews", Profile.TotalReviews)]
            : Array.Empty<ChartDatum>();

    internal StatusBadgeTone ResolveStatusTone(string status)
        => status.Trim().ToLowerInvariant() switch
        {
            "active" => StatusBadgeTone.Success,
            "inactive" => StatusBadgeTone.Warning,
            "archived" => StatusBadgeTone.Neutral,
            _ => StatusBadgeTone.Info
        };
}
