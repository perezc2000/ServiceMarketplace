using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using ServiceMarketplace.SharedUI.Components.Product;
using ServiceMarketplace.SharedUI.Components.Primitives;

namespace ServiceMarketplace.Mobile.Professional.Components.Pages;

public partial class Home : ComponentBase
{
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [CascadingParameter] private Task<AuthenticationState>? AuthenticationStateTask { get; set; }
    private string SearchQuery { get; set; } = string.Empty;
    private bool IsAuthenticated { get; set; }

    private IReadOnlyList<KpiPreview> Kpis =>
    [
        new("Active bookings", "12", "+3 this week", "Execution load is healthy"),
        new("Quote reply rate", "86%", "Above service benchmark", "Momentum stays strong"),
        new("Repeat customers", "41%", "Stable month-over-month", "Retention is trending well")
    ];

    private IReadOnlyList<AgendaItemModel> AgendaItems =>
    [
        new("A1", "Kitchen deep clean", "09:30", "Confirmed", "Zone North"),
        new("A2", "Quote walkthrough", "12:00", "InProgress", "Virtual follow-up"),
        new("A3", "Window service", "16:00", "AwaitingProviderConfirmation", "Customer waiting")
    ];

    private IReadOnlyList<ActiveBookingPreview> ActiveBookings =>
    [
        new("Kitchen deep clean", "Recurring client", "Confirmed", StatusBadgeTone.Success, "Today, 9:30 AM", "Zone North", "$180", "Arrival notes and supplies are already confirmed."),
        new("Window service", "New customer", "AwaitingProviderConfirmation", StatusBadgeTone.Warning, "Today, 4:00 PM", "Zone West", "$220", "Customer is waiting on final confirmation and arrival note.")
    ];

    private IReadOnlyList<string> TrustBadges => ["Verified", "Fast response", "Reputation-backed"];

    protected override async Task OnParametersSetAsync()
    {
        var authState = AuthenticationStateTask is null
            ? null
            : await AuthenticationStateTask;

        IsAuthenticated = authState?.User?.Identity?.IsAuthenticated ?? false;
    }

    private Task GoToBookings()
    {
        Navigation.NavigateTo("/bookings");
        return Task.CompletedTask;
    }

    private Task OnSearchQueryChanged(string value)
    {
        SearchQuery = value;
        return Task.CompletedTask;
    }

    private Task GoToQuoteInbox()
    {
        Navigation.NavigateTo("/quote-inbox");
        return Task.CompletedTask;
    }

    private Task GoToOnboarding()
    {
        Navigation.NavigateTo("/onboarding");
        return Task.CompletedTask;
    }

    private Task GoToLogin()
    {
        Navigation.NavigateTo("/login");
        return Task.CompletedTask;
    }

    private sealed record KpiPreview(string Label, string Value, string Trend, string Footnote);

    private sealed record ActiveBookingPreview(
        string Title,
        string Subtitle,
        string Status,
        StatusBadgeTone StatusTone,
        string ScheduledFor,
        string Location,
        string PriceLabel,
        string Summary);
}
