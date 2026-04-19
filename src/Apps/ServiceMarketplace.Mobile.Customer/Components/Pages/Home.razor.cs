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
        new("Trusted now", "Home cleaning", "Recurring and one-time visits"),
        new("Ready today", "Handyman", "Quick repairs and installs"),
        new("Seasonal care", "Lawn care", "Weekly maintenance and cleanups"),
        new("Comfort", "HVAC support", "Diagnostics and tune-ups")
    ];

    private IReadOnlyList<HomeServicePreview> RecommendedServices =>
    [
        new("Weekend refresh cleaning", "Spark House Co.", "Top-rated recurring care with same-week availability.", "$120 visit", "Open tomorrow", 4.9m, 182, "Popular", "Great for returning customers.", ["Verified", "Insured"]),
        new("Quick-fix handyman window", "Fixline Home", "Small repair slots with arrival windows sized for busy schedules.", "$95 minimum", "This afternoon", 4.8m, 96, "Fast response", "Ideal for multi-task repair lists.", ["Background checked"]),
        new("Spring lawn reset", "Green Street Yard", "Season-start cleanup and edging packaged for mobile-first booking.", "$140 package", "Saturday morning", 4.7m, 121, "Seasonal", "Neighborhood favorite in active zones.", ["Verified", "Top reviewed"])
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

    private sealed record HomeCategoryPreview(string Eyebrow, string Title, string Detail);

    private sealed record HomeServicePreview(
        string Title,
        string ProviderName,
        string Summary,
        string PriceLabel,
        string AvailabilityText,
        decimal Rating,
        int ReviewCount,
        string Badge,
        string SecondaryText,
        IReadOnlyList<string> TrustBadges);
}
