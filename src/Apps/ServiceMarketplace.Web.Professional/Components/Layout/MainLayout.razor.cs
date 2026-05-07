using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using ServiceMarketplace.SharedUI.Components.Navigation;

namespace ServiceMarketplace.Web.Professional.Components.Layout;

public partial class MainLayout : LayoutComponentBase
{
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [CascadingParameter] private Task<AuthenticationState>? AuthenticationStateTask { get; set; }

    private string TopSearchQuery { get; set; } = string.Empty;
    private bool IsAuthenticated { get; set; }

    private static readonly IReadOnlyList<string> TrustBadges =
    [
        "Verified identity",
        "High completion rate",
        "Preferred response speed"
    ];

    private IReadOnlyList<AppNavItem> RailNavigationItems =>
        IsAuthenticated
            ? [
                new("Home", "/", "home", null, IsActive("/")),
                new("Quote inbox", "/quote-inbox", "quote-inbox", "2", IsActive("/quote-inbox")),
                new("Offerings", "/offerings", "offerings", null, IsActive("/offerings")),
                new("Onboarding", "/onboarding", "onboarding", null, IsActive("/onboarding")),
                new("Bookings", "/bookings", "bookings", "Today", IsActive("/bookings")),
                new("Account", "/account", "account", null, IsActive("/account"))
              ]
            : [
                new("Home", "/", "home", null, IsActive("/"))
              ];

    protected override async Task OnParametersSetAsync()
    {
        var authState = AuthenticationStateTask is null
            ? null
            : await AuthenticationStateTask;

        IsAuthenticated = authState?.User?.Identity?.IsAuthenticated ?? false;
    }

    private bool IsActive(string href)
    {
        var current = Navigation.ToBaseRelativePath(Navigation.Uri);
        var normalizedCurrent = string.IsNullOrWhiteSpace(current) ? "/" : $"/{current.TrimStart('/')}";
        var normalizedHref = string.IsNullOrWhiteSpace(href) ? "/" : href;

        return normalizedHref == "/"
            ? normalizedCurrent == "/"
            : normalizedCurrent.StartsWith(normalizedHref, StringComparison.OrdinalIgnoreCase);
    }

    private void GoToLogin() => Navigation.NavigateTo("/login");

    private void GoToRegister() => Navigation.NavigateTo("/register");

    private void GoToQuoteInbox() => Navigation.NavigateTo("/quote-inbox");

    private Task OnTopSearchChanged(string value)
    {
        TopSearchQuery = value;
        return Task.CompletedTask;
    }

    private Task RunTopSearch()
    {
        var target = IsAuthenticated
            ? (string.IsNullOrWhiteSpace(TopSearchQuery)
                ? "/quote-inbox"
                : $"/quote-inbox?query={Uri.EscapeDataString(TopSearchQuery.Trim())}")
            : "/login";

        Navigation.NavigateTo(target);
        return Task.CompletedTask;
    }
}
