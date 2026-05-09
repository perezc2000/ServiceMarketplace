using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Routing;
using ServiceMarketplace.AppFoundation.Auth;

namespace ServiceMarketplace.SharedUI.Components.Feature.Auth;

public partial class AuthRouteView : ComponentBase
{
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Inject] private AuthenticationStateProvider AuthenticationStateProvider { get; set; } = default!;

    [Parameter, EditorRequired] public RouteData RouteData { get; set; } = default!;
    [Parameter, EditorRequired] public Type DefaultLayout { get; set; } = default!;
    [Parameter, EditorRequired] public AppSurfaceAuthConfiguration Surface { get; set; } = default!;
    [Parameter, EditorRequired] public Func<IReadOnlyCollection<string>, bool, CancellationToken, Task<AppAuthBootstrapSnapshot>> ResolveAuthenticationAsync { get; set; } = default!;
    [Parameter] public bool PreferBiometricBootstrap { get; set; } = true;

    private bool _shouldRenderRoute;
    private bool _isLoading = true;
    private string _loadingText = "Preparing your workspace...";
    private string? _statusMessage;
    private string? _errorMessage;
    private string _panelTitle = "Authentication";
    private string? _panelDescription = "Resolving the correct shell state before the route renders.";
    private string? _pendingRedirect;

    protected override async Task OnParametersSetAsync()
    {
        _shouldRenderRoute = false;
        _pendingRedirect = null;
        _isLoading = true;
        _loadingText = "Preparing your workspace...";
        _statusMessage = null;
        _errorMessage = null;
        _panelTitle = "Authentication";
        _panelDescription = "Resolving the correct shell state before the route renders.";

        var currentRelative = Navigation.ToBaseRelativePath(Navigation.Uri);
        var currentPath = AppAuthRouting.NormalizePath(currentRelative);
        var currentRoute = string.IsNullOrWhiteSpace(currentRelative)
            ? "/"
            : "/" + currentRelative.TrimStart('/');

        var bootstrapSnapshot = await ResolveAuthenticationAsync(
            Surface.AllowedRoles,
            PreferBiometricBootstrap,
            CancellationToken.None);

        var authState = await AuthenticationStateProvider.GetAuthenticationStateAsync();
        var user = authState.User;
        var isAuthenticated = user.Identity?.IsAuthenticated ?? false;
        var routeRule = AppAuthRouting.ResolveRule(currentPath, Surface.RouteRules);

        if (bootstrapSnapshot.State == AppAuthViewState.AccessDenied && !isAuthenticated)
        {
            _errorMessage = bootstrapSnapshot.Message;
            _pendingRedirect = Surface.HomePath;
            _panelTitle = "Redirecting";
            _panelDescription = "This surface is not valid for the restored session.";
            return;
        }

        switch (routeRule.AccessKind)
        {
            case AppRouteAccessKind.Public:
                _shouldRenderRoute = true;
                _isLoading = false;
                return;

            case AppRouteAccessKind.AnonOnly:
                if (isAuthenticated)
                {
                    _pendingRedirect = AppAuthRouting.ResolvePostAuthDestination(
                        ReadQueryValue("returnUrl"),
                        Surface.HomePath);

                    _statusMessage = "Taking you back to your workspace...";
                    _panelTitle = "Redirecting";
                    _panelDescription = "Authenticated users never remain on sign-in or registration routes.";
                    return;
                }

                _shouldRenderRoute = true;
                _isLoading = false;
                return;

            case AppRouteAccessKind.Protected:
                if (!isAuthenticated)
                {
                    _pendingRedirect = AppAuthRouting.BuildLoginRedirect(
                        Surface.LoginPath,
                        currentRoute,
                        "Please sign in to continue.");

                    _statusMessage = "Redirecting to sign in...";
                    _panelTitle = "Authentication required";
                    _panelDescription = "Protected routes never render before access is resolved.";
                    return;
                }

                _shouldRenderRoute = true;
                _isLoading = false;
                return;

            case AppRouteAccessKind.SurfaceProtected:
                if (!isAuthenticated)
                {
                    _pendingRedirect = AppAuthRouting.BuildLoginRedirect(
                        Surface.LoginPath,
                        currentRoute,
                        "Please sign in to continue.");

                    _statusMessage = "Redirecting to sign in...";
                    _panelTitle = "Authentication required";
                    _panelDescription = "Protected routes never render before access is resolved.";
                    return;
                }

                var allowedRoles = routeRule.AllowedRoles ?? Surface.AllowedRoles;
                if (!AppAuthRouting.UserHasAnyRole(user, allowedRoles))
                {
                    _pendingRedirect = Surface.HomePath;
                    _panelTitle = "Redirecting";
                    _panelDescription = "This route does not belong to the current surface.";
                    _statusMessage = "Opening the correct workspace...";
                    return;
                }

                _shouldRenderRoute = true;
                _isLoading = false;
                return;
        }
    }

    protected override Task OnAfterRenderAsync(bool firstRender)
    {
        if (!string.IsNullOrWhiteSpace(_pendingRedirect))
        {
            var target = _pendingRedirect;
            _pendingRedirect = null;

            if (!string.Equals(target, "/" + Navigation.ToBaseRelativePath(Navigation.Uri).TrimStart('/'), StringComparison.OrdinalIgnoreCase))
            {
                Navigation.NavigateTo(target!, replace: true);
            }
        }

        return Task.CompletedTask;
    }

    private string? ReadQueryValue(string key)
    {
        var uri = Navigation.ToAbsoluteUri(Navigation.Uri);
        if (string.IsNullOrWhiteSpace(uri.Query))
        {
            return null;
        }

        var pairs = uri.Query.TrimStart('?')
            .Split('&', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        foreach (var pair in pairs)
        {
            var parts = pair.Split('=', 2);
            if (parts.Length == 2 && string.Equals(parts[0], key, StringComparison.OrdinalIgnoreCase))
            {
                return Uri.UnescapeDataString(parts[1]);
            }
        }

        return null;
    }
}
