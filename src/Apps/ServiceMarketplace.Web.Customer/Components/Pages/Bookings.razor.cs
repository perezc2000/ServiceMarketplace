using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using ServiceMarketplace.AppFoundation.Auth;
using ServiceMarketplace.Contracts.Marketplace;
using ServiceMarketplace.Contracts.Reputation;
using ServiceMarketplace.SharedUI.Components.Feature.Booking;

namespace ServiceMarketplace.Web.Customer.Components.Pages;

public partial class Bookings
{
    [Inject] private AppAuthApiClient AuthApiClient { get; set; } = default!;
    [CascadingParameter] private Task<AuthenticationState> AuthenticationStateTask { get; set; } = default!;
    [SupplyParameterFromQuery] private string? OfferingId { get; set; }

    protected bool IsLoaded { get; private set; }
    protected bool IsBusy { get; private set; }
    protected string? ErrorMessage { get; private set; }
    protected string? StatusMessage { get; private set; }
    protected InstantBookingEditorModel InstantEditor { get; } = new();
    protected BookingConfirmationEditorModel ConfirmationEditor { get; } = new();
    protected BookingRescheduleEditorModel RescheduleEditor { get; } = new();
    protected BookingReviewEditorModel ReviewEditor { get; } = new();
    protected List<ServiceOfferingSearchItemResponse> InstantBookOfferings { get; } = [];
    protected List<BookingSummaryResponse> BookingsList { get; } = [];
    protected IReadOnlyList<BookingSummaryResponse> BookingItems => BookingsList;
    protected BookingDetailResponse? SelectedBooking { get; private set; }
    protected CustomerBookingReviewContextResponse? ReviewContext { get; private set; }

    protected override async Task OnParametersSetAsync()
    {
        if (!string.IsNullOrWhiteSpace(OfferingId))
        {
            InstantEditor.OfferingId = OfferingId;
        }

        await LoadAsync();
    }

    protected async Task CreateInstantBookingAsync()
        => await ExecuteAsync(async accessToken =>
        {
            var result = await AuthApiClient.CreateInstantBookingAsync(
                accessToken,
                new CreateInstantBookingRequest(
                    InstantEditor.OfferingId,
                    InstantEditor.CoverageZoneCode,
                    ParseUtc(InstantEditor.ScheduledStartsAtUtcText),
                    ParseUtc(InstantEditor.ScheduledEndsAtUtcText),
                    new BookingAddressRequest(InstantEditor.Line1, EmptyToNull(InstantEditor.Line2), InstantEditor.City, InstantEditor.Region, InstantEditor.PostalCode, InstantEditor.CountryCode, InstantEditor.AddressType),
                    EmptyToNull(InstantEditor.CustomerNotes),
                    AppAuthApiClient.CreateIdempotencyKey("instant-booking")),
                CancellationToken.None);

            if (result.IsFailure)
            {
                ErrorMessage = result.Error!.Message;
                return;
            }

            StatusMessage = "Instant booking created.";
            await LoadAsync(result.Value!.Id);
        });

    protected async Task SelectBookingAsync(string bookingId) => await LoadAsync(bookingId);

    protected async Task ConfirmBookingAsync(string bookingId)
        => await ExecuteAsync(async accessToken =>
        {
            var result = await AuthApiClient.ConfirmCustomerBookingAsync(
                accessToken,
                bookingId,
                new ConfirmCustomerBookingRequest(
                    new BookingAddressRequest(ConfirmationEditor.Line1, EmptyToNull(ConfirmationEditor.Line2), ConfirmationEditor.City, ConfirmationEditor.Region, ConfirmationEditor.PostalCode, ConfirmationEditor.CountryCode, ConfirmationEditor.AddressType),
                    EmptyToNull(ConfirmationEditor.CustomerNotes),
                    AppAuthApiClient.CreateIdempotencyKey("booking-confirm")),
                CancellationToken.None);

            if (result.IsFailure)
            {
                ErrorMessage = result.Error!.Message;
                return;
            }

            SelectedBooking = result.Value!;
            StatusMessage = "Booking details confirmed.";
            await RefreshListAsync(accessToken);
        });

    protected async Task CancelBookingAsync(string bookingId)
        => await ExecuteAsync(async accessToken =>
        {
            var result = await AuthApiClient.CancelCustomerBookingAsync(
                accessToken,
                bookingId,
                new CancelBookingRequest("Customer cancelled the booking from the workspace.", AppAuthApiClient.CreateIdempotencyKey("booking-cancel")),
                CancellationToken.None);

            if (result.IsFailure)
            {
                ErrorMessage = result.Error!.Message;
                return;
            }

            SelectedBooking = result.Value!;
            StatusMessage = "Booking cancelled.";
            await RefreshListAsync(accessToken);
        });

    protected async Task RequestRescheduleAsync(string bookingId)
        => await ExecuteAsync(async accessToken =>
        {
            var result = await AuthApiClient.RequestCustomerBookingRescheduleAsync(
                accessToken,
                bookingId,
                new RescheduleBookingRequest(
                    ParseUtc(RescheduleEditor.RequestedStartsAtUtcText),
                    ParseUtc(RescheduleEditor.RequestedEndsAtUtcText),
                    EmptyToNull(RescheduleEditor.Note),
                    AppAuthApiClient.CreateIdempotencyKey("customer-reschedule")),
                CancellationToken.None);

            if (result.IsFailure)
            {
                ErrorMessage = result.Error!.Message;
                return;
            }

            SelectedBooking = result.Value!;
            StatusMessage = "Reschedule request submitted.";
            await RefreshListAsync(accessToken);
        });

    protected async Task AcceptRescheduleAsync(string bookingId)
        => await ExecuteAsync(async accessToken =>
        {
            var result = await AuthApiClient.AcceptCustomerBookingRescheduleAsync(accessToken, bookingId, CancellationToken.None);
            if (result.IsFailure)
            {
                ErrorMessage = result.Error!.Message;
                return;
            }

            SelectedBooking = result.Value!;
            StatusMessage = "Provider reschedule accepted.";
            await RefreshListAsync(accessToken);
        });

    protected async Task DeclineRescheduleAsync(string bookingId)
        => await ExecuteAsync(async accessToken =>
        {
            var result = await AuthApiClient.DeclineCustomerBookingRescheduleAsync(accessToken, bookingId, CancellationToken.None);
            if (result.IsFailure)
            {
                ErrorMessage = result.Error!.Message;
                return;
            }

            SelectedBooking = result.Value!;
            StatusMessage = "Provider reschedule declined.";
            await RefreshListAsync(accessToken);
        });

    protected async Task SubmitReviewAsync(string bookingId)
        => await ExecuteAsync(async accessToken =>
        {
            var result = await AuthApiClient.CreateCustomerBookingReviewAsync(
                accessToken,
                bookingId,
                new CreateReviewRequest(int.Parse(ReviewEditor.RatingText, CultureInfo.InvariantCulture), ReviewEditor.Comment, AppAuthApiClient.CreateIdempotencyKey("booking-review")),
                CancellationToken.None);

            if (result.IsFailure)
            {
                ErrorMessage = result.Error!.Message;
                return;
            }

            ReviewContext = result.Value!;
            StatusMessage = "Review submitted.";
            await LoadSelectedBookingAsync(accessToken, bookingId);
            await RefreshListAsync(accessToken);
        });

    private async Task LoadAsync(string? selectedBookingId = null)
    {
        ErrorMessage = null;
        var accessToken = await GetAccessTokenAsync();
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            ErrorMessage = "This page requires an authenticated customer session.";
            IsLoaded = true;
            return;
        }

        await RefreshListAsync(accessToken);
        await LoadInstantOfferingsAsync();

        var resolvedBookingId = selectedBookingId ?? SelectedBooking?.Id ?? BookingsList.FirstOrDefault()?.Id;
        if (!string.IsNullOrWhiteSpace(resolvedBookingId))
        {
            await LoadSelectedBookingAsync(accessToken, resolvedBookingId);
        }
        else
        {
            SelectedBooking = null;
            ReviewContext = null;
        }

        IsLoaded = true;
    }

    private async Task RefreshListAsync(string accessToken)
    {
        var listResult = await AuthApiClient.ListCustomerBookingsAsync(accessToken, CancellationToken.None);
        if (listResult.IsFailure)
        {
            ErrorMessage = listResult.Error!.Message;
            return;
        }

        BookingsList.Clear();
        BookingsList.AddRange(listResult.Value!);
    }

    private async Task LoadInstantOfferingsAsync()
    {
        var offeringsResult = await AuthApiClient.SearchMarketplaceOfferingsAsync(
            new SearchServiceOfferingsRequest(null, null, null, null, null, null, null, false, true, "newest", 0, 12),
            CancellationToken.None);

        if (offeringsResult.IsFailure)
        {
            return;
        }

        InstantBookOfferings.Clear();
        InstantBookOfferings.AddRange(offeringsResult.Value!.Items);
    }

    private async Task LoadSelectedBookingAsync(string accessToken, string bookingId)
    {
        var bookingResult = await AuthApiClient.GetCustomerBookingAsync(accessToken, bookingId, CancellationToken.None);
        if (bookingResult.IsSuccess)
        {
            SelectedBooking = bookingResult.Value!;
        }

        var reviewContextResult = await AuthApiClient.GetCustomerBookingReviewContextAsync(accessToken, bookingId, CancellationToken.None);
        if (reviewContextResult.IsSuccess)
        {
            ReviewContext = reviewContextResult.Value!;
        }
        else if (bookingResult.IsSuccess)
        {
            ReviewContext = null;
        }
    }

    private async Task ExecuteAsync(Func<string, Task> operation)
    {
        IsBusy = true;
        ErrorMessage = null;
        var accessToken = await GetAccessTokenAsync();
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            ErrorMessage = "This page requires an authenticated customer session.";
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

    private static DateTime ParseUtc(string value) => DateTime.SpecifyKind(DateTime.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal), DateTimeKind.Utc);
    private static string? EmptyToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
