using System.Security.Claims;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using ServiceMarketplace.AppFoundation.Auth;
using ServiceMarketplace.Contracts.Marketplace;

namespace ServiceMarketplace.Web.Admin.Components.Pages;

public partial class Bookings
{
    [Inject] private AppAuthApiClient AuthApiClient { get; set; } = default!;
    [CascadingParameter] private Task<AuthenticationState> AuthenticationStateTask { get; set; } = default!;

    protected bool IsLoaded { get; private set; }
    protected bool IsBusy { get; private set; }
    protected string? ErrorMessage { get; private set; }
    protected string? StatusMessage { get; private set; }
    protected List<BookingSummaryResponse> BookingsList { get; } = [];
    protected IReadOnlyList<BookingSummaryResponse> BookingItems => BookingsList;
    protected BookingDetailResponse? SelectedBooking { get; private set; }

    protected override async Task OnParametersSetAsync() => await LoadAsync();

    protected Task SelectBookingAsync(string bookingId) => LoadAsync(bookingId);

    private async Task LoadAsync(string? bookingId = null)
    {
        ErrorMessage = null;
        var accessToken = await GetAccessTokenAsync();
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            ErrorMessage = "This page requires an authenticated admin session.";
            IsLoaded = true;
            return;
        }

        var listResult = await AuthApiClient.ListAdminBookingsAsync(accessToken, null, CancellationToken.None);
        if (listResult.IsFailure)
        {
            ErrorMessage = listResult.Error!.Message;
            IsLoaded = true;
            return;
        }

        BookingsList.Clear();
        BookingsList.AddRange(listResult.Value!);

        var resolved = bookingId ?? SelectedBooking?.Id ?? BookingsList.FirstOrDefault()?.Id;
        if (!string.IsNullOrWhiteSpace(resolved))
        {
            var detailResult = await AuthApiClient.GetAdminBookingAsync(accessToken, resolved, CancellationToken.None);
            if (detailResult.IsSuccess)
            {
                SelectedBooking = detailResult.Value!;
            }
        }

        IsLoaded = true;
    }

    private async Task<string?> GetAccessTokenAsync()
    {
        var authState = await AuthenticationStateTask;
        return authState.User.FindFirst("sm_access_token")?.Value ?? authState.User.FindFirst(ClaimTypes.Hash)?.Value;
    }
}
