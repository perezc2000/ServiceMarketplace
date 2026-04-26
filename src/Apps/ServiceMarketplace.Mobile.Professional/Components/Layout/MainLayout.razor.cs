using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using ServiceMarketplace.SharedUI.Components.Navigation;

namespace ServiceMarketplace.Mobile.Professional.Components.Layout;

public partial class MainLayout : LayoutComponentBase
{
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [CascadingParameter] private Task<AuthenticationState>? AuthenticationStateTask { get; set; }

    private string TopSearchQuery { get; set; } = string.Empty;
    private bool IsAuthenticated { get; set; }

    private IReadOnlyList<AppNavItem> DrawerNavigationItems =>
        IsAuthenticated
            ? [
                new("Home", "/", null, null, IsActive("/")),
                new("Quote inbox", "/quote-inbox", null, "2", IsActive("/quote-inbox")),
                new("Offerings", "/offerings", null, null, IsActive("/offerings")),
                new("Onboarding", "/onboarding", null, null, IsActive("/onboarding")),
                new("Bookings", "/bookings", null, null, IsActive("/bookings")),
                new("Account", "/account", null, null, IsActive("/account"))
              ]
            : [
                new("Home", "/", null, null, IsActive("/")),
                new("Onboarding", "/onboarding", null, null, IsActive("/onboarding")),
                new("Sign in", "/login", null, null, IsActive("/login"))
              ];

    private IReadOnlyList<AppNavItem> BottomNavigationItems =>
        IsAuthenticated
            ? [
                new("Home", "/", null, null, IsActive("/")),
                new("Quotes", "/quote-inbox", null, "2", IsActive("/quote-inbox")),
                new("Jobs", "/bookings", null, null, IsActive("/bookings")),
                new("Profile", "/account", null, null, IsActive("/account"))
              ]
            : [
                new("Home", "/", null, null, IsActive("/")),
                new("Onboarding", "/onboarding", null, null, IsActive("/onboarding")),
                new("Sign in", "/login", null, null, IsActive("/login"))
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

    private Task GoToBookings()
    {
        Navigation.NavigateTo("/bookings");
        return Task.CompletedTask;
    }

    private Task GoToQuoteInbox()
    {
        Navigation.NavigateTo("/quote-inbox");
        return Task.CompletedTask;
    }

    private Task GoToLogin()
    {
        Navigation.NavigateTo("/login");
        return Task.CompletedTask;
    }
}
