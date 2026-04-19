using Microsoft.AspNetCore.Components;
using ServiceMarketplace.Contracts.Marketplace;
using ServiceMarketplace.Contracts.Reputation;
using ServiceMarketplace.SharedUI.Components.Inputs;
using ServiceMarketplace.SharedUI.Components.Primitives;

namespace ServiceMarketplace.SharedUI.Components.Feature.Booking;

public partial class CustomerBookingsWorkspace : ComponentBase
{
    [Parameter] public bool IsLoaded { get; set; }
    [Parameter] public bool IsBusy { get; set; }
    [Parameter] public string? ErrorMessage { get; set; }
    [Parameter] public string? StatusMessage { get; set; }
    [Parameter] public string Title { get; set; } = "Bookings";
    [Parameter] public string Description { get; set; } = "Create instant bookings, confirm accepted quotes, manage reschedules, and leave post-completion reviews.";
    [Parameter, EditorRequired] public InstantBookingEditorModel InstantEditor { get; set; } = new();
    [Parameter, EditorRequired] public BookingConfirmationEditorModel ConfirmationEditor { get; set; } = new();
    [Parameter, EditorRequired] public BookingRescheduleEditorModel RescheduleEditor { get; set; } = new();
    [Parameter, EditorRequired] public BookingReviewEditorModel ReviewEditor { get; set; } = new();
    [Parameter] public IReadOnlyList<ServiceOfferingSearchItemResponse> InstantBookOfferings { get; set; } = Array.Empty<ServiceOfferingSearchItemResponse>();
    [Parameter] public IReadOnlyList<BookingSummaryResponse> Bookings { get; set; } = Array.Empty<BookingSummaryResponse>();
    [Parameter] public BookingDetailResponse? SelectedBooking { get; set; }
    [Parameter] public CustomerBookingReviewContextResponse? ReviewContext { get; set; }
    [Parameter] public EventCallback OnCreateInstantBooking { get; set; }
    [Parameter] public EventCallback<string> OnSelectBooking { get; set; }
    [Parameter] public EventCallback<string> OnConfirmBooking { get; set; }
    [Parameter] public EventCallback<string> OnCancelBooking { get; set; }
    [Parameter] public EventCallback<string> OnRequestReschedule { get; set; }
    [Parameter] public EventCallback<string> OnAcceptReschedule { get; set; }
    [Parameter] public EventCallback<string> OnDeclineReschedule { get; set; }
    [Parameter] public EventCallback<string> OnSubmitReview { get; set; }

    internal IReadOnlyList<SelectInputOption> InstantOfferingOptions
        => InstantBookOfferings
            .Select(offering => new SelectInputOption(offering.OfferingId, $"{offering.ProviderDisplayName} - {offering.Title}"))
            .ToArray();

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

    internal bool CanConfirm(BookingDetailResponse? booking) => booking?.AvailableActions?.CanConfirmByCustomer ?? false;
    internal bool CanCancel(BookingDetailResponse? booking) => booking?.AvailableActions?.CanCancelByCustomer ?? false;
    internal bool CanRequestReschedule(BookingDetailResponse? booking) => booking?.AvailableActions?.CanRequestCustomerReschedule ?? false;
    internal bool CanAcceptReschedule(BookingDetailResponse? booking) => booking?.AvailableActions?.CanAcceptCustomerReschedule ?? false;
    internal bool CanDeclineReschedule(BookingDetailResponse? booking) => booking?.AvailableActions?.CanDeclineCustomerReschedule ?? false;
    internal bool CanReview(BookingDetailResponse? booking) => booking?.AvailableActions?.CanCreateReview == true && ReviewContext?.CanSubmitReview == true;
    internal ReviewResponse? CurrentReview => ReviewContext?.Review;

    internal void SetOfferingId(string value) => InstantEditor.OfferingId = value;
    internal void SetCoverageZoneCode(string value) => InstantEditor.CoverageZoneCode = value;
    internal void SetScheduledStartsAtUtcText(string value) => InstantEditor.ScheduledStartsAtUtcText = value;
    internal void SetScheduledEndsAtUtcText(string value) => InstantEditor.ScheduledEndsAtUtcText = value;
    internal Task SetScheduledStartsOnUtc(DateTime? value)
    {
        InstantEditor.ScheduledStartsOnUtc = value;
        return Task.CompletedTask;
    }

    internal Task SetScheduledStartsTimeUtc(TimeOnly? value)
    {
        InstantEditor.ScheduledStartsTimeUtc = value;
        return Task.CompletedTask;
    }

    internal Task SetScheduledEndsOnUtc(DateTime? value)
    {
        InstantEditor.ScheduledEndsOnUtc = value;
        return Task.CompletedTask;
    }

    internal Task SetScheduledEndsTimeUtc(TimeOnly? value)
    {
        InstantEditor.ScheduledEndsTimeUtc = value;
        return Task.CompletedTask;
    }
    internal void SetInstantLine1(string value) => InstantEditor.Line1 = value;
    internal void SetInstantLine2(string value) => InstantEditor.Line2 = value;
    internal void SetInstantCity(string value) => InstantEditor.City = value;
    internal void SetInstantRegion(string value) => InstantEditor.Region = value;
    internal void SetInstantPostalCode(string value) => InstantEditor.PostalCode = value;
    internal void SetInstantCountryCode(string value) => InstantEditor.CountryCode = value;
    internal void SetInstantAddressType(string value) => InstantEditor.AddressType = value;
    internal void SetInstantCustomerNotes(string value) => InstantEditor.CustomerNotes = value;
    internal void SetConfirmationLine1(string value) => ConfirmationEditor.Line1 = value;
    internal void SetConfirmationLine2(string value) => ConfirmationEditor.Line2 = value;
    internal void SetConfirmationCity(string value) => ConfirmationEditor.City = value;
    internal void SetConfirmationRegion(string value) => ConfirmationEditor.Region = value;
    internal void SetConfirmationPostalCode(string value) => ConfirmationEditor.PostalCode = value;
    internal void SetConfirmationCountryCode(string value) => ConfirmationEditor.CountryCode = value;
    internal void SetConfirmationAddressType(string value) => ConfirmationEditor.AddressType = value;
    internal void SetConfirmationCustomerNotes(string value) => ConfirmationEditor.CustomerNotes = value;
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
    internal void SetReviewRatingText(string value) => ReviewEditor.RatingText = value;
    internal void SetReviewComment(string value) => ReviewEditor.Comment = value;

    internal Task TriggerCreateInstantBookingAsync() => OnCreateInstantBooking.InvokeAsync();
    internal Task TriggerSelectBookingAsync(string bookingId) => OnSelectBooking.InvokeAsync(bookingId);
    internal Task TriggerConfirmBookingAsync(string bookingId) => OnConfirmBooking.InvokeAsync(bookingId);
    internal Task TriggerCancelBookingAsync(string bookingId) => OnCancelBooking.InvokeAsync(bookingId);
    internal Task TriggerRequestRescheduleAsync(string bookingId) => OnRequestReschedule.InvokeAsync(bookingId);
    internal Task TriggerAcceptRescheduleAsync(string bookingId) => OnAcceptReschedule.InvokeAsync(bookingId);
    internal Task TriggerDeclineRescheduleAsync(string bookingId) => OnDeclineReschedule.InvokeAsync(bookingId);
    internal Task TriggerSubmitReviewAsync(string bookingId) => OnSubmitReview.InvokeAsync(bookingId);
}
