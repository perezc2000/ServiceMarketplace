using Microsoft.AspNetCore.Components;
using ServiceMarketplace.SharedUI.Components.Data;
using ServiceMarketplace.SharedUI.Components.Product;

namespace ServiceMarketplace.Web.Customer.Components.Pages;

public partial class Home : ComponentBase
{
    [Inject] private NavigationManager Navigation { get; set; } = default!;

    private static readonly IReadOnlyList<HomeCategoryModel> Categories =
    [
        new("Home care", "Most booked", "Cleaning and upkeep", "Repeat-ready services with strong retention and quick rebooking behavior.", "High repeat demand"),
        new("Urgent repair", "Fast response", "Break/fix help", "Jobs where trust and response speed matter more than long-form browsing.", "Quote or instant book"),
        new("Seasonal prep", "Recurring", "Maintenance cycles", "Services that convert well when customers understand the long-term value.", "Built for lifecycle growth"),
        new("Property support", "Premium", "Complex jobs", "Higher-ticket requests that benefit from quote comparison before booking.", "Commercial + residential")
    ];

    private static readonly IReadOnlyList<string> TrustBadges =
    [
        "Identity verified",
        "Reputation-backed ratings",
        "Coverage confirmed"
    ];

    private static readonly IReadOnlyList<ChartDatum> TrustDistribution =
    [
        new("5 stars", 180),
        new("4 stars", 74),
        new("3 stars", 18),
        new("2 stars", 8),
        new("1 star", 4)
    ];

    private static readonly IReadOnlyList<HomeServiceCardModel> FeaturedServices =
    [
        new("Home cleaning", "Spark Home Services", "A polished residential cleaning experience with repeat booking support.", "$95 visit minimum", "Next opening tomorrow", 4.9m, 182, "Top rated", "Strong repeat-booking retention in dense neighborhoods.", [ "Verified", "Repeat customers", "Responsive" ], "cleaning", "/discover", "/quotes"),
        new("Appliance repair", "Northside Repair Co.", "Diagnosis-first repairs for urgent appliance issues and follow-up visits.", "$120 diagnostic visit", "Same-week appointment", 4.7m, 94, "Urgent help", "Best for break/fix needs where customers want visible trust before booking.", [ "Licensed", "Parts-ready", "Verified" ], "repair", "/discover", "/quotes"),
        new("Seasonal maintenance", "Civic Property Care", "Preventive service plans for homes that need steady upkeep instead of one-off visits.", "Plans from $160", "Recurring slots available", 4.8m, 138, "Recurring", "A clean path for subscription-style follow-up services later in the roadmap.", [ "Maintenance ready", "Trusted", "Coverage confirmed" ], "maintenance", "/discover", "/quotes")
    ];

    private static readonly IReadOnlyList<OverviewMetricModel> OverviewMetrics =
    [
        new("Spent this month", "$1,860", "↑", "12% vs last month", "positive"),
        new("Active bookings", "3", "↑", "1 new", "positive"),
        new("Avg. rating given", "4.9", "★", "From 28 reviews", "accent")
    ];

    private static readonly IReadOnlyList<RecentBookingModel> RecentBookings =
    [
        new("AC repair", "Today · 10:00 AM", "Confirmed", "repair"),
        new("Electrical installation", "Tomorrow · 2:00 PM", "Confirmed", "electrical"),
        new("Plumbing service", "May 28 · 11:00 AM", "Pending", "plumbing")
    ];

    private static readonly IReadOnlyList<CategoryShareModel> TopCategoryShare =
    [
        new("Cleaning", 32),
        new("Repairs", 28),
        new("HVAC", 20),
        new("Lawn care", 12),
        new("Other", 8)
    ];

    private string SearchTerm { get; set; } = string.Empty;

    private Task OnSearchTermChanged(string value)
    {
        SearchTerm = value;
        return Task.CompletedTask;
    }

    private void GoToDiscovery()
    {
        var target = string.IsNullOrWhiteSpace(SearchTerm)
            ? "/discover"
            : $"/discover?query={Uri.EscapeDataString(SearchTerm)}";

        Navigation.NavigateTo(target);
    }

    private void GoToQuotes() => Navigation.NavigateTo("/quotes");

    private void GoToBookings() => Navigation.NavigateTo("/bookings");

    private void Open(string href) => Navigation.NavigateTo(href);

    private sealed record HomeServiceCardModel(
        string Title,
        string ProviderName,
        string Summary,
        string PriceLabel,
        string AvailabilityText,
        decimal Rating,
        int ReviewCount,
        string Badge,
        string SecondaryText,
        IReadOnlyList<string> TrustBadges,
        string ThumbnailKey,
        string PrimaryHref,
        string SecondaryHref);

    private sealed record HomeCategoryModel(
        string Eyebrow,
        string Badge,
        string Title,
        string Summary,
        string Meta);

    private sealed record OverviewMetricModel(string Label, string Value, string TrendIcon, string TrendText, string TrendTone);

    private sealed record RecentBookingModel(string Title, string Meta, string Status, string ThumbnailKey);

    private sealed record CategoryShareModel(string Label, int Value);
}
