using Microsoft.AspNetCore.Components;
using ServiceMarketplace.Contracts.Marketplace;
using ServiceMarketplace.SharedUI.Components.Product;
using ServiceMarketplace.SharedUI.Components.Primitives;

namespace ServiceMarketplace.SharedUI.Components.Feature.Booking;

public partial class ProviderBookingsWorkspace : ComponentBase
{
    [Parameter] public bool IsLoaded { get; set; }
    [Parameter] public bool IsBusy { get; set; }
    [Parameter] public string? ErrorMessage { get; set; }
    [Parameter] public string? StatusMessage { get; set; }
    [Parameter, EditorRequired] public ProviderBookingExecutionEditorModel Editor { get; set; } = new();
    [Parameter, EditorRequired] public BookingRescheduleEditorModel RescheduleEditor { get; set; } = new();
    [Parameter] public IReadOnlyList<BookingSummaryResponse> Bookings { get; set; } = Array.Empty<BookingSummaryResponse>();
    [Parameter] public BookingDetailResponse? SelectedBooking { get; set; }
    [Parameter] public ProviderBookingScheduleResponse? Schedule { get; set; }
    [Parameter] public EventCallback<string> OnSelectBooking { get; set; }
    [Parameter] public EventCallback<string> OnAcceptBooking { get; set; }
    [Parameter] public EventCallback<string> OnRejectBooking { get; set; }
    [Parameter] public EventCallback<string> OnRequestReschedule { get; set; }
    [Parameter] public EventCallback<string> OnAcceptReschedule { get; set; }
    [Parameter] public EventCallback<string> OnDeclineReschedule { get; set; }
    [Parameter] public EventCallback<string> OnStartWork { get; set; }
    [Parameter] public EventCallback<string> OnUploadEvidence { get; set; }
    [Parameter] public EventCallback<string> OnCompleteWork { get; set; }

    internal IReadOnlyList<AgendaItemModel> AgendaItems
        => Schedule?.ScheduledBookings
               .Select(booking => new AgendaItemModel(
                   booking.Id,
                   booking.ServiceTitle,
                   booking.ScheduledStartsAtUtc.ToString("u"),
                   booking.Status,
                   booking.CoverageZoneCode))
               .ToArray()
           ?? Array.Empty<AgendaItemModel>();

    internal IReadOnlyList<string> WorkingWindowItems
        => Schedule?.WeeklyWindows
               .Select(window => $"{window.DayOfWeek}: {window.StartsAtLocalTime} - {window.EndsAtLocalTime}")
               .ToArray()
           ?? Array.Empty<string>();

    internal IReadOnlyList<string> BlockedPeriodItems
        => Schedule?.BlockedPeriods
               .Select(period => $"{period.StartsAtUtc:u} - {period.EndsAtUtc:u}")
               .ToArray()
           ?? Array.Empty<string>();

    internal StatusBadgeTone MapTone(string status)
        => status switch
        {
            "Confirmed" => StatusBadgeTone.Success,
            "Completed" => StatusBadgeTone.Success,
            "InProgress" => StatusBadgeTone.Info,
            "AwaitingProviderConfirmation" => StatusBadgeTone.Warning,
            "ReschedulePending" => StatusBadgeTone.Warning,
            "Cancelled" => StatusBadgeTone.Danger,
            _ => StatusBadgeTone.Neutral
        };

    internal bool CanAccept(BookingDetailResponse? booking) => booking?.AvailableActions?.CanAcceptByProvider ?? false;
    internal bool CanReject(BookingDetailResponse? booking) => booking?.AvailableActions?.CanRejectByProvider ?? false;
    internal bool CanReschedule(BookingDetailResponse? booking) => booking?.AvailableActions?.CanRequestProviderReschedule ?? false;
    internal bool CanAnswerReschedule(BookingDetailResponse? booking)
        => CanAcceptReschedule(booking) || CanDeclineReschedule(booking);
    internal bool CanAcceptReschedule(BookingDetailResponse? booking) => booking?.AvailableActions?.CanAcceptProviderReschedule ?? false;
    internal bool CanDeclineReschedule(BookingDetailResponse? booking) => booking?.AvailableActions?.CanDeclineProviderReschedule ?? false;
    internal bool CanStart(BookingDetailResponse? booking) => booking?.AvailableActions?.CanStartByProvider ?? false;
    internal bool CanUploadEvidence(BookingDetailResponse? booking) => booking?.AvailableActions?.CanUploadEvidenceByProvider ?? false;
    internal bool CanComplete(BookingDetailResponse? booking) => booking?.AvailableActions?.CanCompleteByProvider ?? false;

    internal void SetDecisionNotes(string value) => Editor.DecisionNotes = value;
    internal void SetRejectReason(string value) => Editor.RejectReason = value;
    internal void SetEvidenceKeysCsv(string value) => Editor.EvidenceKeysCsv = value;
    internal void SetCompletionSummary(string value) => Editor.CompletionSummary = value;
    internal void SetRequestedStartsAtUtcText(string value) => RescheduleEditor.RequestedStartsAtUtcText = value;
    internal void SetRequestedEndsAtUtcText(string value) => RescheduleEditor.RequestedEndsAtUtcText = value;
    internal Task SetRequestedStartsOnUtc(DateTime? value)
    {
        RescheduleEditor.RequestedStartsOnUtc = value;
        return Task.CompletedTask;
    }

    internal Task SetRequestedStartsTimeUtc(TimeOnly? value)
    {
        RescheduleEditor.RequestedStartsTimeUtc = value;
        return Task.CompletedTask;
    }

    internal Task SetRequestedEndsOnUtc(DateTime? value)
    {
        RescheduleEditor.RequestedEndsOnUtc = value;
        return Task.CompletedTask;
    }

    internal Task SetRequestedEndsTimeUtc(TimeOnly? value)
    {
        RescheduleEditor.RequestedEndsTimeUtc = value;
        return Task.CompletedTask;
    }
    internal void SetRescheduleNote(string value) => RescheduleEditor.Note = value;

    internal Task TriggerSelectBookingAsync(string bookingId) => OnSelectBooking.InvokeAsync(bookingId);
    internal Task TriggerAcceptBookingAsync(string bookingId) => OnAcceptBooking.InvokeAsync(bookingId);
    internal Task TriggerRejectBookingAsync(string bookingId) => OnRejectBooking.InvokeAsync(bookingId);
    internal Task TriggerRequestRescheduleAsync(string bookingId) => OnRequestReschedule.InvokeAsync(bookingId);
    internal Task TriggerAcceptRescheduleAsync(string bookingId) => OnAcceptReschedule.InvokeAsync(bookingId);
    internal Task TriggerDeclineRescheduleAsync(string bookingId) => OnDeclineReschedule.InvokeAsync(bookingId);
    internal Task TriggerStartWorkAsync(string bookingId) => OnStartWork.InvokeAsync(bookingId);
    internal Task TriggerUploadEvidenceAsync(string bookingId) => OnUploadEvidence.InvokeAsync(bookingId);
    internal Task TriggerCompleteWorkAsync(string bookingId) => OnCompleteWork.InvokeAsync(bookingId);
}
