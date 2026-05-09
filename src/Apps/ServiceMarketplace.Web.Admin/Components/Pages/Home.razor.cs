using Microsoft.AspNetCore.Components;
using ServiceMarketplace.SharedUI.Components.Data;
using ServiceMarketplace.SharedUI.Components.Product;

namespace ServiceMarketplace.Web.Admin.Components.Pages;

public partial class Home : ComponentBase
{
    [Inject] private NavigationManager Navigation { get; set; } = default!;

    private static readonly IReadOnlyList<AdminKpiModel> Metrics =
    [
        new("Open provider reviews", "18", "+4 since yesterday", "Keep onboarding throughput healthy."),
        new("Live bookings", "264", "91 scheduled today", "Operational oversight now has a real dashboard shell."),
        new("Published categories", "42", "3 awaiting review", "Discovery structure remains ready for growth."),
        new("Escalations", "5", "2 need same-day follow-up", "Keep quality work visible before it spreads.")
    ];

    private static readonly IReadOnlyList<ModerationSummaryMetricModel> ModerationMetrics =
    [
        new("Pending submissions", "18", "Most are concentrated in new provider verification."),
        new("Flagged reviews", "7", "Reputation moderation remains its own bounded context."),
        new("Critical incidents", "2", "Both have owners assigned and visible escalation paths.")
    ];

    private static readonly IReadOnlyList<ChartDatum> RatingDistribution =
    [
        new("5 stars", 1260),
        new("4 stars", 402),
        new("3 stars", 111),
        new("2 stars", 44),
        new("1 star", 25)
    ];

    private static readonly IReadOnlyList<TimelineEntryModel> Timeline =
    [
        new("Morning review queue", "Provider verification and moderation work are triaged from the same command surface.", "Confirmed", "08:15"),
        new("Taxonomy update", "A discovery category change is staged for approval.", "InProgress", "10:40"),
        new("Ops review", "Booking health and incident posture are rechecked before close of day.", "AwaitingProviderConfirmation", "17:00")
    ];

    private static readonly IReadOnlyList<AdminQueueRow> QueueRows =
    [
        new("Provider verification", "Northside Repair Co.", "Pending", "09:10"),
        new("Flagged review", "Spark Home Services", "Escalated", "10:05"),
        new("Taxonomy update", "Commercial cleaning", "In review", "11:30"),
        new("Incident triage", "Late-arrival claim", "Assigned", "13:20")
    ];

    private static readonly IReadOnlyList<DataGridColumn<AdminQueueRow>> QueueColumns =
    [
        new("Queue", row => row.Queue, "32%"),
        new("Subject", row => row.Subject, "28%"),
        new("Status", row => row.Status, "20%"),
        new("Updated", row => row.UpdatedAt, "20%")
    ];

    private static readonly IReadOnlyList<RecommendedQueueItem> RecommendedItems =
    [
        new("Provider verification", "18 pending", "Critical path"),
        new("Flagged reviews", "7 awaiting action", "Trust protection"),
        new("Taxonomy updates", "3 staged", "Discovery hygiene")
    ];

    private Task GoToProviderReviews()
    {
        Navigation.NavigateTo("/providers/reviews");
        return Task.CompletedTask;
    }

    private Task GoToTaxonomy()
    {
        Navigation.NavigateTo("/taxonomy");
        return Task.CompletedTask;
    }

    private sealed record AdminKpiModel(string Label, string Value, string Trend, string Footnote);
    private sealed record AdminQueueRow(string Queue, string Subject, string Status, string UpdatedAt);
    private sealed record RecommendedQueueItem(string Title, string Meta, string Badge);
}
