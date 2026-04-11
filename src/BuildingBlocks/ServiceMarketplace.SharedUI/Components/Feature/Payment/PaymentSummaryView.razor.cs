using Microsoft.AspNetCore.Components;
using ServiceMarketplace.SharedUI.Components.Primitives;

namespace ServiceMarketplace.SharedUI.Components.Feature.Payment;

public partial class PaymentSummaryView : ComponentBase
{
    [Parameter, EditorRequired] public string Title { get; set; } = string.Empty;
    [Parameter] public string Description { get; set; } = string.Empty;
    [Parameter] public string PaymentReference { get; set; } = string.Empty;
    [Parameter] public string PaymentStatus { get; set; } = string.Empty;
    [Parameter] public string AuthorizedAmountLabel { get; set; } = string.Empty;
    [Parameter] public string CapturedAmountLabel { get; set; } = string.Empty;
    [Parameter] public string RefundedAmountLabel { get; set; } = string.Empty;
    [Parameter] public string PayoutReadinessLabel { get; set; } = string.Empty;
    [Parameter] public StatusBadgeTone StatusTone { get; set; } = StatusBadgeTone.Info;
}
