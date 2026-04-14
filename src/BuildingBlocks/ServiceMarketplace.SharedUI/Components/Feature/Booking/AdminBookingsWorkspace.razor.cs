using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ServiceMarketplace.Contracts.Marketplace;
using ServiceMarketplace.SharedUI.Components.Primitives;

namespace ServiceMarketplace.SharedUI.Components.Feature.Booking;

public partial class AdminBookingsWorkspace : ComponentBase
{
    [Parameter] public bool IsLoaded { get; set; }
    [Parameter] public bool IsBusy { get; set; }
    [Parameter] public string? ErrorMessage { get; set; }
    [Parameter] public string? StatusMessage { get; set; }
    [Parameter] public IReadOnlyList<BookingSummaryResponse> Bookings { get; set; } = Array.Empty<BookingSummaryResponse>();
    [Parameter] public BookingDetailResponse? SelectedBooking { get; set; }
    [Parameter] public EventCallback<string> OnSelectBooking { get; set; }

    internal StatusBadgeTone MapTone(string status)
        => status switch
        {
            "Confirmed" => StatusBadgeTone.Success,
            "Completed" => StatusBadgeTone.Success,
            "InProgress" => StatusBadgeTone.Info,
            "Cancelled" => StatusBadgeTone.Danger,
            _ => StatusBadgeTone.Warning
        };

    private Task HandleSelectBooking(string bookingId, MouseEventArgs _) => OnSelectBooking.InvokeAsync(bookingId);

    internal Task TriggerSelectBookingAsync(string bookingId) => OnSelectBooking.InvokeAsync(bookingId);
}
