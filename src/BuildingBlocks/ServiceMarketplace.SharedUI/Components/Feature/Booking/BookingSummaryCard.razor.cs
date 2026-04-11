using Microsoft.AspNetCore.Components;
using ServiceMarketplace.SharedUI.Components.Primitives;

namespace ServiceMarketplace.SharedUI.Components.Feature.Booking;

public partial class BookingSummaryCard : ComponentBase
{
    [Parameter, EditorRequired] public string Title { get; set; } = string.Empty;
    [Parameter] public string Description { get; set; } = string.Empty;
    [Parameter] public string Summary { get; set; } = string.Empty;
    [Parameter] public string BookingReference { get; set; } = string.Empty;
    [Parameter] public string BookingStatus { get; set; } = string.Empty;
    [Parameter] public string ScheduledForLabel { get; set; } = string.Empty;
    [Parameter] public string LocationLabel { get; set; } = string.Empty;
    [Parameter] public StatusBadgeTone StatusTone { get; set; } = StatusBadgeTone.Info;
}
