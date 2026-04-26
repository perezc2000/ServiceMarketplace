using Microsoft.AspNetCore.Components;
using ServiceMarketplace.SharedUI.Components.Primitives;
using ServiceMarketplace.SharedUI.Components.Product;

namespace ServiceMarketplace.Web.Professional.Components.Pages;

public partial class Home : ComponentBase
{
    [Inject] private NavigationManager Navigation { get; set; } = default!;

    private static readonly IReadOnlyList<ProviderKpiModel> Kpis =
    [
        new("Today revenue", "$1,860", "+12% vs last week", "Includes completed and confirmed jobs."),
        new("Active jobs", "9", "3 require immediate action", "Keep execution moving during peak hours."),
        new("Quote win rate", "61%", "+5 pts this month", "Reputation and response speed are helping conversion.")
    ];

    private static readonly IReadOnlyList<AgendaItemModel> AgendaItems =
    [
        new("1", "Window cleaning", "08:30", "Confirmed", "Downtown apartment"),
        new("2", "Quote follow-up", "11:00", "Awaiting response", "Commercial lead"),
        new("3", "HVAC maintenance", "14:00", "InProgress", "Recurring customer")
    ];

    private static readonly IReadOnlyList<ProviderBookingCardModel> AssignedBookings =
    [
        new("Downtown office refresh", "Commercial cleaning", "Confirmed", StatusBadgeTone.Success, "Tue, 9:00 - 11:00", "Financial district", "$420", "Team assignment and arrival window are ready for execution.", "/bookings"),
        new("Family apartment maintenance", "Recurring service", "AwaitingProviderConfirmation", StatusBadgeTone.Warning, "Wed, 13:00 - 15:00", "North avenue", "$180", "Customer confirmed scope and is waiting on final provider confirmation.", "/bookings"),
        new("Appliance repair follow-up", "One-off visit", "InProgress", StatusBadgeTone.Info, "Today, 16:00 - 17:30", "South towers", "$135", "Parts arrived and the technician can close the job today.", "/bookings")
    ];

    private void Open(string href) => Navigation.NavigateTo(href);

    private sealed record ProviderBookingCardModel(
        string Title,
        string Subtitle,
        string Status,
        StatusBadgeTone StatusTone,
        string ScheduledFor,
        string Location,
        string PriceLabel,
        string Summary,
        string Href);

    private sealed record ProviderKpiModel(string Label, string Value, string Trend, string Footnote);
}
