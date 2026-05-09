using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using ServiceMarketplace.SharedUI.Components.Data;
using ServiceMarketplace.SharedUI.Components.Primitives;
using ServiceMarketplace.SharedUI.Components.Product;

namespace ServiceMarketplace.Mobile.Admin.Components.Pages;

public partial class Home : ComponentBase
{
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [CascadingParameter] private Task<AuthenticationState>? AuthenticationStateTask { get; set; }
    private string SearchQuery { get; set; } = string.Empty;
    private bool IsAuthenticated { get; set; }

    private IReadOnlyList<KpiPreview> Kpis =>
    [
        new("Items to review", "18", "Provider queue elevated", "Needs same-day action"),
        new("Urgent incidents", "3", "Stable vs. yesterday", "No escalation yet"),
        new("Bookings at risk", "7", "Mostly confirmation lag", "Operationally watchlist"),
        new("Taxonomy requests", "5", "Low volume", "Backlog is manageable")
    ];

    private IReadOnlyList<ModerationSummaryMetricModel> ModerationMetrics =>
    [
        new("Provider reviews", "18", "12 waiting on decision"),
        new("Reputation flags", "4", "Two customer comments need a closer look"),
        new("Compliance notes", "3", "Document follow-up still pending")
    ];

    private IReadOnlyList<ChartDatum> ReviewDistribution =>
    [
        new("5 stars", 62),
        new("4 stars", 24),
        new("3 stars", 8),
        new("2 stars", 4),
        new("1 star", 2)
    ];

    private IReadOnlyList<AlertPreview> Alerts =>
    [
        new("Provider escalation", "High priority", "Two new provider-review escalations arrived from the same metro zone.", "Respond within 60 minutes", StatusBadgeTone.Danger, false),
        new("Review moderation", "Needs attention", "A flagged review is affecting a top-performing provider listing.", "Reputation-sensitive", StatusBadgeTone.Warning, false),
        new("Coverage drift", "Monitor", "One service category lost active coverage after recent provider status changes.", "Follow up in taxonomy", StatusBadgeTone.Info, true)
    ];

    protected override async Task OnParametersSetAsync()
    {
        var authState = AuthenticationStateTask is null
            ? null
            : await AuthenticationStateTask;

        IsAuthenticated = authState?.User?.Identity?.IsAuthenticated ?? false;
    }

    private Task GoToLogin()
    {
        Navigation.NavigateTo("/login");
        return Task.CompletedTask;
    }

    private Task OnSearchQueryChanged(string value)
    {
        SearchQuery = value;
        return Task.CompletedTask;
    }

    private Task GoToProviderReviews()
    {
        Navigation.NavigateTo("/providers/reviews");
        return Task.CompletedTask;
    }

    private sealed record KpiPreview(string Label, string Value, string Trend, string Footnote);

    private sealed record AlertPreview(
        string Title,
        string Status,
        string Detail,
        string Meta,
        StatusBadgeTone Tone,
        bool IsMuted);
}
