using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using ServiceMarketplace.SharedUI.Components.Navigation;

namespace ServiceMarketplace.Mobile.Admin.Components.Layout;

public partial class MainLayout : LayoutComponentBase
{
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [CascadingParameter] private Task<AuthenticationState>? AuthenticationStateTask { get; set; }

    private string TopSearchQuery { get; set; } = string.Empty;
    private bool IsAuthenticated { get; set; }

    private IReadOnlyList<AppNavItem> NavigationItems =>
        IsAuthenticated
            ? [
                new("Home", "/", "home", null, IsActive("/")),
                new("Provider reviews", "/providers/reviews", "reviews", "18", IsActive("/providers/reviews")),
                new("Bookings", "/bookings", "bookings", null, IsActive("/bookings")),
                new("Taxonomy", "/taxonomy", "taxonomy", null, IsActive("/taxonomy")),
                new("Account", "/account", "account", null, IsActive("/account"))
              ]
            : [
                new("Home", "/", "home", null, IsActive("/")),
                new("Sign in", "/login", "account", null, IsActive("/login"))
              ];

    private IReadOnlyList<AppNavItem> BottomNavigationItems =>
        IsAuthenticated
            ? [
                new("Home", "/", "home", null, IsActive("/")),
                new("Bookings", "/bookings", "bookings", null, IsActive("/bookings")),
                new("Queue", "/providers/reviews", "reviews", "18", IsActive("/providers/reviews")),
                new("Taxonomy", "/taxonomy", "taxonomy", null, IsActive("/taxonomy")),
                new("Profile", "/account", "account", null, IsActive("/account"))
              ]
            : [
                new("Home", "/", "home", null, IsActive("/")),
                new("Sign in", "/login", "account", null, IsActive("/login"))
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
                ? "/providers/reviews"
                : $"/providers/reviews?query={Uri.EscapeDataString(TopSearchQuery.Trim())}")
            : "/login";

        Navigation.NavigateTo(target);
        return Task.CompletedTask;
    }

    private Task GoToProviderReviews()
    {
        Navigation.NavigateTo("/providers/reviews");
        return Task.CompletedTask;
    }

    private Task GoToAccount()
    {
        Navigation.NavigateTo("/account");
        return Task.CompletedTask;
    }

    private Task GoToLogin()
    {
        Navigation.NavigateTo("/login");
        return Task.CompletedTask;
    }
}
