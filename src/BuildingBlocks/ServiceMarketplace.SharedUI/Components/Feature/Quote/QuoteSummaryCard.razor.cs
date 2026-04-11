using Microsoft.AspNetCore.Components;
using ServiceMarketplace.SharedUI.Components.Primitives;

namespace ServiceMarketplace.SharedUI.Components.Feature.Quote;

public partial class QuoteSummaryCard : ComponentBase
{
    [Parameter, EditorRequired] public string Title { get; set; } = string.Empty;
    [Parameter] public string Description { get; set; } = string.Empty;
    [Parameter] public string Summary { get; set; } = string.Empty;
    [Parameter] public string QuoteNumber { get; set; } = string.Empty;
    [Parameter] public string QuoteStatus { get; set; } = string.Empty;
    [Parameter] public string QuotedAmountLabel { get; set; } = string.Empty;
    [Parameter] public string ExpiresLabel { get; set; } = string.Empty;
    [Parameter] public StatusBadgeTone StatusTone { get; set; } = StatusBadgeTone.Info;
}
