using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

namespace ServiceMarketplace.Mobile.Customer.Components.Pages;

public partial class Home : ComponentBase
{
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [CascadingParameter] private Task<AuthenticationState>? AuthenticationStateTask { get; set; }

    private string SearchQuery { get; set; } = string.Empty;
    private bool IsAuthenticated { get; set; }

    private IReadOnlyList<HomeCategoryPreview> Categories =>
    [
        new("cleaning", "Cleaning", "Home cleaning"),
        new("repairs", "Repairs", "Handyman"),
        new("hvac", "HVAC", "Comfort support"),
        new("lawn-care", "Lawn care", "Seasonal care"),
        new("plumbing", "Plumbing", "Water repairs")
    ];

    private IReadOnlyList<HomeServicePreview> RecommendedServices =>
    [
        new("AC Repair", "From $120", 4.9m, "sm-service-photo--repair"),
        new("Electrical Installation", "From $150", 4.8m, "sm-service-photo--electrical"),
        new("Plumbing Service", "From $75", 4.7m, "sm-service-photo--plumbing")
    ];

    private IReadOnlyList<string> TrustBadges => ["Verified providers", "Reputation-backed ratings", "Booking-safe scheduling"];

    protected override async Task OnParametersSetAsync()
    {
        var authState = AuthenticationStateTask is null
            ? null
            : await AuthenticationStateTask;

        IsAuthenticated = authState?.User?.Identity?.IsAuthenticated ?? false;
    }

    private Task OnSearchQueryChanged(string value)
    {
        SearchQuery = value;
        return Task.CompletedTask;
    }

    private Task GoToDiscover()
    {
        var target = string.IsNullOrWhiteSpace(SearchQuery)
            ? "/discover"
            : $"/discover?query={Uri.EscapeDataString(SearchQuery.Trim())}";

        Navigation.NavigateTo(target);
        return Task.CompletedTask;
    }

    private Task GoToBookings()
    {
        Navigation.NavigateTo("/bookings");
        return Task.CompletedTask;
    }

    private Task GoToAccount()
    {
        Navigation.NavigateTo("/account");
        return Task.CompletedTask;
    }

    private Task GoToQuotes()
    {
        Navigation.NavigateTo("/quotes");
        return Task.CompletedTask;
    }

    private Task GoToLogin()
    {
        Navigation.NavigateTo("/login");
        return Task.CompletedTask;
    }

    private sealed record HomeCategoryPreview(string Icon, string Title, string Detail);

    private sealed record HomeServicePreview(string Title, string PriceLabel, decimal Rating, string PhotoClass);
}
