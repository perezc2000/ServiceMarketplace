using System.Globalization;
using Microsoft.AspNetCore.Components;
using ServiceMarketplace.AppFoundation.Auth;
using ServiceMarketplace.Contracts.Marketplace;
using ServiceMarketplace.SharedUI.Components.Feature.Booking;

namespace ServiceMarketplace.Mobile.Professional.Components.Pages;

public partial class Bookings
{
    [Inject] private AppAuthApiClient AuthApiClient { get; set; } = default!;
    [Inject] private AppAuthSessionStore SessionStore { get; set; } = default!;

    protected bool IsLoaded { get; private set; }
    protected bool IsBusy { get; private set; }
    protected string? ErrorMessage { get; private set; }
    protected string? StatusMessage { get; private set; }
    protected ProviderBookingExecutionEditorModel Editor { get; } = new();
    protected BookingRescheduleEditorModel RescheduleEditor { get; } = new();
    protected List<BookingSummaryResponse> BookingsList { get; } = [];
    protected IReadOnlyList<BookingSummaryResponse> BookingItems => BookingsList;
    protected BookingDetailResponse? SelectedBooking { get; private set; }
    protected ProviderBookingScheduleResponse? Schedule { get; private set; }

    protected override async Task OnParametersSetAsync() => await LoadAsync();

    protected Task SelectBookingAsync(string bookingId) => LoadAsync(bookingId);
    protected Task AcceptBookingAsync(string bookingId) => ExecuteProviderMutationAsync(bookingId, (token, id) => AuthApiClient.AcceptProviderBookingAsync(token, id, new ProviderBookingDecisionRequest(Editor.DecisionNotes, AppAuthApiClient.CreateIdempotencyKey("provider-booking-accept")), CancellationToken.None), "Booking accepted.");
    protected Task RejectBookingAsync(string bookingId) => ExecuteProviderMutationAsync(bookingId, (token, id) => AuthApiClient.RejectProviderBookingAsync(token, id, new RejectBookingRequest(Editor.RejectReason, AppAuthApiClient.CreateIdempotencyKey("provider-booking-reject")), CancellationToken.None), "Booking rejected.");
    protected Task RequestRescheduleAsync(string bookingId) => ExecuteProviderMutationAsync(bookingId, (token, id) => AuthApiClient.RequestProviderBookingRescheduleAsync(token, id, new RescheduleBookingRequest(ParseUtc(RescheduleEditor.RequestedStartsAtUtcText), ParseUtc(RescheduleEditor.RequestedEndsAtUtcText), RescheduleEditor.Note, AppAuthApiClient.CreateIdempotencyKey("provider-reschedule")), CancellationToken.None), "Reschedule proposed.");
    protected Task AcceptRescheduleAsync(string bookingId) => ExecuteProviderMutationAsync(bookingId, (token, id) => AuthApiClient.AcceptProviderBookingRescheduleAsync(token, id, CancellationToken.None), "Reschedule accepted.");
    protected Task DeclineRescheduleAsync(string bookingId) => ExecuteProviderMutationAsync(bookingId, (token, id) => AuthApiClient.DeclineProviderBookingRescheduleAsync(token, id, CancellationToken.None), "Reschedule declined.");
    protected Task StartWorkAsync(string bookingId) => ExecuteProviderMutationAsync(bookingId, (token, id) => AuthApiClient.StartProviderBookingAsync(token, id, CancellationToken.None), "Work started.");
    protected Task UploadEvidenceAsync(string bookingId) => ExecuteProviderMutationAsync(bookingId, (token, id) => AuthApiClient.UploadProviderBookingEvidenceAsync(token, id, new UploadBookingEvidenceRequest(Editor.EvidenceKeysCsv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries), AppAuthApiClient.CreateIdempotencyKey("provider-evidence")), CancellationToken.None), "Evidence attached.");
    protected Task CompleteWorkAsync(string bookingId) => ExecuteProviderMutationAsync(bookingId, (token, id) => AuthApiClient.CompleteProviderBookingAsync(token, id, new CompleteBookingRequest(Editor.CompletionSummary, Editor.EvidenceKeysCsv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries), AppAuthApiClient.CreateIdempotencyKey("provider-complete")), CancellationToken.None), "Booking completed.");

    private async Task LoadAsync(string? bookingId = null)
    {
        ErrorMessage = null;
        var accessToken = SessionStore.Session?.AccessToken;
        if (string.IsNullOrWhiteSpace(accessToken)) { ErrorMessage = "This page requires an authenticated provider session."; IsLoaded = true; return; }
        await RefreshAsync(accessToken);
        var scheduleResult = await AuthApiClient.GetProviderBookingScheduleAsync(accessToken, CancellationToken.None);
        if (scheduleResult.IsSuccess) { Schedule = scheduleResult.Value!; }
        var resolved = bookingId ?? SelectedBooking?.Id ?? BookingsList.FirstOrDefault()?.Id;
        if (!string.IsNullOrWhiteSpace(resolved))
        {
            var detailResult = await AuthApiClient.GetProviderBookingAsync(accessToken, resolved, CancellationToken.None);
            if (detailResult.IsSuccess) { SelectedBooking = detailResult.Value!; }
        }
        IsLoaded = true;
    }

    private async Task RefreshAsync(string accessToken)
    {
        var listResult = await AuthApiClient.ListProviderBookingsAsync(accessToken, CancellationToken.None);
        if (listResult.IsFailure) { ErrorMessage = listResult.Error!.Message; return; }
        BookingsList.Clear();
        BookingsList.AddRange(listResult.Value!);
    }

    private async Task ExecuteProviderMutationAsync(string bookingId, Func<string, string, Task<ServiceMarketplace.SharedKernel.Results.Result<BookingDetailResponse>>> operation, string successMessage)
    {
        IsBusy = true;
        ErrorMessage = null;
        var accessToken = SessionStore.Session?.AccessToken;
        if (string.IsNullOrWhiteSpace(accessToken)) { ErrorMessage = "This page requires an authenticated provider session."; IsBusy = false; return; }
        var result = await operation(accessToken, bookingId);
        if (result.IsFailure) { ErrorMessage = result.Error!.Message; IsBusy = false; return; }
        SelectedBooking = result.Value!;
        StatusMessage = successMessage;
        await RefreshAsync(accessToken);
        IsBusy = false;
    }

    private static DateTime ParseUtc(string value) => DateTime.SpecifyKind(DateTime.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal), DateTimeKind.Utc);
}
