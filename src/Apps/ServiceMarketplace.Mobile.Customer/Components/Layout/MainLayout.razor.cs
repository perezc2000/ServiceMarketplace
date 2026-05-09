using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using ServiceMarketplace.SharedUI.Components.Navigation;

namespace ServiceMarketplace.Mobile.Customer.Components.Layout;

public partial class MainLayout : LayoutComponentBase
{
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [CascadingParameter] private Task<AuthenticationState>? AuthenticationStateTask { get; set; }

    private string TopSearchQuery { get; set; } = string.Empty;
    private bool IsAuthenticated { get; set; }

    private IReadOnlyList<AppNavItem> DrawerNavigationItems =>
        IsAuthenticated
            ? [
                new("Home", "/", "home", null, IsActive("/")),
                new("Discover", "/discover", "discover", null, IsActive("/discover")),
                new("Request", "/quotes", "plus", null, IsActive("/quotes")),
                new("Messages", "/quotes", "messages", "3", IsActive("/messages")),
                new("Quotes", "/quotes", "quotes", null, IsActive("/quotes")),
                new("Bookings", "/bookings", "bookings", null, IsActive("/bookings")),
                new("Account", "/account", "account", null, IsActive("/account"))
              ]
            : [
                new("Home", "/", "home", null, IsActive("/")),
                new("Discover", "/discover", "discover", null, IsActive("/discover")),
                new("Request", "/quotes", "plus", null, IsActive("/quotes")),
                new("Messages", "/login", "messages", "3", IsActive("/messages")),
                new("Sign in", "/login", "account", null, IsActive("/login"))
              ];

    private IReadOnlyList<AppNavItem> BottomNavigationItems =>
        IsAuthenticated
            ? [
                new("Home", "/", "home", null, IsActive("/")),
                new("Discover", "/discover", "discover", null, IsActive("/discover")),
                new("Request", "/quotes", "plus", null, IsActive("/quotes")),
                new("Messages", "/quotes", "messages", "3", IsActive("/messages")),
                new("Profile", "/account", "account", null, IsActive("/account"))
              ]
            : [
                new("Home", "/", "home", null, IsActive("/")),
                new("Discover", "/discover", "discover", null, IsActive("/discover")),
                new("Request", "/quotes", "plus", null, IsActive("/quotes")),
                new("Messages", "/login", "messages", "3", IsActive("/messages")),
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
        var target = string.IsNullOrWhiteSpace(TopSearchQuery)
            ? "/discover"
            : $"/discover?query={Uri.EscapeDataString(TopSearchQuery.Trim())}";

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

    private Task GoToLogin()
    {
        Navigation.NavigateTo("/login");
        return Task.CompletedTask;
    }

    private Task GoToRegister()
    {
        Navigation.NavigateTo("/register");
        return Task.CompletedTask;
    }
}
