using Microsoft.AspNetCore.Components;
using ServiceMarketplace.SharedUI.Components.Primitives;

namespace ServiceMarketplace.SharedUI.Components.Feature.Search;

public partial class SearchResultCard : ComponentBase
{
    [Parameter, EditorRequired] public string Title { get; set; } = string.Empty;
    [Parameter] public string? Subtitle { get; set; }
    [Parameter] public string Summary { get; set; } = string.Empty;
    [Parameter] public string PriceLabel { get; set; } = string.Empty;
    [Parameter] public string CoverageLabel { get; set; } = string.Empty;
    [Parameter] public string RatingLabel { get; set; } = string.Empty;
    [Parameter] public string VerificationStatus { get; set; } = "Pending";
    [Parameter] public StatusBadgeTone VerificationTone { get; set; } = StatusBadgeTone.Info;
    [Parameter] public IReadOnlyList<string> TrustBadges { get; set; } = Array.Empty<string>();
}
