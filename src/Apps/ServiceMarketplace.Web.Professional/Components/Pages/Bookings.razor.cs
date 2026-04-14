using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using ServiceMarketplace.AppFoundation.Auth;
using ServiceMarketplace.Contracts.Marketplace;
using ServiceMarketplace.SharedUI.Components.Feature.Booking;

namespace ServiceMarketplace.Web.Professional.Components.Pages;

public partial class Bookings
{
    [Inject] private AppAuthApiClient AuthApiClient { get; set; } = default!;
    [CascadingParameter] private Task<AuthenticationState> AuthenticationStateTask { get; set; } = default!;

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

    protected async Task AcceptBookingAsync(string bookingId)
        => await ExecuteAsync(async accessToken =>
        {
            var result = await AuthApiClient.AcceptProviderBookingAsync(accessToken, bookingId, new ProviderBookingDecisionRequest(Editor.DecisionNotes, AppAuthApiClient.CreateIdempotencyKey("provider-booking-accept")), CancellationToken.None);
            if (result.IsFailure) { ErrorMessage = result.Error!.Message; return; }
            SelectedBooking = result.Value!;
            StatusMessage = "Booking accepted.";
            await RefreshAsync(accessToken);
        });

    protected async Task RejectBookingAsync(string bookingId)
        => await ExecuteAsync(async accessToken =>
        {
            var result = await AuthApiClient.RejectProviderBookingAsync(accessToken, bookingId, new RejectBookingRequest(Editor.RejectReason, AppAuthApiClient.CreateIdempotencyKey("provider-booking-reject")), CancellationToken.None);
            if (result.IsFailure) { ErrorMessage = result.Error!.Message; return; }
            SelectedBooking = result.Value!;
            StatusMessage = "Booking rejected.";
            await RefreshAsync(accessToken);
        });

    protected async Task RequestRescheduleAsync(string bookingId)
        => await ExecuteAsync(async accessToken =>
        {
            var result = await AuthApiClient.RequestProviderBookingRescheduleAsync(
                accessToken,
                bookingId,
                new RescheduleBookingRequest(
                    ParseUtc(RescheduleEditor.RequestedStartsAtUtcText),
                    ParseUtc(RescheduleEditor.RequestedEndsAtUtcText),
                    RescheduleEditor.Note,
                    AppAuthApiClient.CreateIdempotencyKey("provider-reschedule")),
                CancellationToken.None);
            if (result.IsFailure) { ErrorMessage = result.Error!.Message; return; }
            SelectedBooking = result.Value!;
            StatusMessage = "Reschedule proposed.";
            await RefreshAsync(accessToken);
        });

    protected async Task AcceptRescheduleAsync(string bookingId)
        => await ExecuteAsync(async accessToken =>
        {
            var result = await AuthApiClient.AcceptProviderBookingRescheduleAsync(accessToken, bookingId, CancellationToken.None);
            if (result.IsFailure) { ErrorMessage = result.Error!.Message; return; }
            SelectedBooking = result.Value!;
            StatusMessage = "Reschedule accepted.";
            await RefreshAsync(accessToken);
        });

    protected async Task DeclineRescheduleAsync(string bookingId)
        => await ExecuteAsync(async accessToken =>
        {
            var result = await AuthApiClient.DeclineProviderBookingRescheduleAsync(accessToken, bookingId, CancellationToken.None);
            if (result.IsFailure) { ErrorMessage = result.Error!.Message; return; }
            SelectedBooking = result.Value!;
            StatusMessage = "Reschedule declined.";
            await RefreshAsync(accessToken);
        });

    protected async Task StartWorkAsync(string bookingId)
        => await ExecuteAsync(async accessToken =>
        {
            var result = await AuthApiClient.StartProviderBookingAsync(accessToken, bookingId, CancellationToken.None);
            if (result.IsFailure) { ErrorMessage = result.Error!.Message; return; }
            SelectedBooking = result.Value!;
            StatusMessage = "Work started.";
            await RefreshAsync(accessToken);
        });

    protected async Task UploadEvidenceAsync(string bookingId)
        => await ExecuteAsync(async accessToken =>
        {
            var keys = Editor.EvidenceKeysCsv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var result = await AuthApiClient.UploadProviderBookingEvidenceAsync(accessToken, bookingId, new UploadBookingEvidenceRequest(keys, AppAuthApiClient.CreateIdempotencyKey("provider-evidence")), CancellationToken.None);
            if (result.IsFailure) { ErrorMessage = result.Error!.Message; return; }
            SelectedBooking = result.Value!;
            StatusMessage = "Evidence attached.";
            await RefreshAsync(accessToken);
        });

    protected async Task CompleteWorkAsync(string bookingId)
        => await ExecuteAsync(async accessToken =>
        {
            var keys = Editor.EvidenceKeysCsv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var result = await AuthApiClient.CompleteProviderBookingAsync(accessToken, bookingId, new CompleteBookingRequest(Editor.CompletionSummary, keys, AppAuthApiClient.CreateIdempotencyKey("provider-complete")), CancellationToken.None);
            if (result.IsFailure) { ErrorMessage = result.Error!.Message; return; }
            SelectedBooking = result.Value!;
            StatusMessage = "Booking completed.";
            await RefreshAsync(accessToken);
        });

    private async Task LoadAsync(string? selectedBookingId = null)
    {
        ErrorMessage = null;
        var accessToken = await GetAccessTokenAsync();
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            ErrorMessage = "This page requires an authenticated provider session.";
            IsLoaded = true;
            return;
        }

        await RefreshAsync(accessToken);
        var scheduleResult = await AuthApiClient.GetProviderBookingScheduleAsync(accessToken, CancellationToken.None);
        if (scheduleResult.IsSuccess)
        {
            Schedule = scheduleResult.Value!;
        }

        var resolved = selectedBookingId ?? SelectedBooking?.Id ?? BookingsList.FirstOrDefault()?.Id;
        if (!string.IsNullOrWhiteSpace(resolved))
        {
            var bookingResult = await AuthApiClient.GetProviderBookingAsync(accessToken, resolved, CancellationToken.None);
            if (bookingResult.IsSuccess)
            {
                SelectedBooking = bookingResult.Value!;
            }
        }

        IsLoaded = true;
    }

    private async Task RefreshAsync(string accessToken)
    {
        var listResult = await AuthApiClient.ListProviderBookingsAsync(accessToken, CancellationToken.None);
        if (listResult.IsFailure)
        {
            ErrorMessage = listResult.Error!.Message;
            return;
        }

        BookingsList.Clear();
        BookingsList.AddRange(listResult.Value!);
    }

    private async Task ExecuteAsync(Func<string, Task> operation)
    {
        IsBusy = true;
        ErrorMessage = null;
        var accessToken = await GetAccessTokenAsync();
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            ErrorMessage = "This page requires an authenticated provider session.";
            IsBusy = false;
            return;
        }

        await operation(accessToken);
        IsBusy = false;
    }

    private async Task<string?> GetAccessTokenAsync()
    {
        var authState = await AuthenticationStateTask;
        return authState.User.FindFirst("sm_access_token")?.Value ?? authState.User.FindFirst(ClaimTypes.Hash)?.Value;
    }

    private static DateTime ParseUtc(string value)
        => DateTime.SpecifyKind(
            DateTime.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal),
            DateTimeKind.Utc);
}
