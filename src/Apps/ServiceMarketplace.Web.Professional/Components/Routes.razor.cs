using ServiceMarketplace.AppFoundation.Auth;
using ServiceMarketplace.Contracts.Security;

namespace ServiceMarketplace.Web.Professional.Components;

public partial class Routes
{
    private static readonly AppSurfaceAuthConfiguration Surface = new(
        "professional-web",
        "/",
        "/login",
        "/register",
        [SystemRoles.Professional, SystemRoles.ProviderManager],
        [
            new("/", AppRouteAccessKind.Public),
            new("/login", AppRouteAccessKind.AnonOnly),
            new("/register", AppRouteAccessKind.AnonOnly),
            new("/quote-inbox", AppRouteAccessKind.SurfaceProtected, [SystemRoles.Professional, SystemRoles.ProviderManager], true),
            new("/offerings", AppRouteAccessKind.SurfaceProtected, [SystemRoles.Professional, SystemRoles.ProviderManager], true),
            new("/onboarding", AppRouteAccessKind.SurfaceProtected, [SystemRoles.Professional, SystemRoles.ProviderManager], true),
            new("/bookings", AppRouteAccessKind.SurfaceProtected, [SystemRoles.Professional, SystemRoles.ProviderManager], true),
            new("/account", AppRouteAccessKind.SurfaceProtected, [SystemRoles.Professional, SystemRoles.ProviderManager]),
            new("/forbidden", AppRouteAccessKind.Public),
            new("/not-found", AppRouteAccessKind.Public),
            new("/Error", AppRouteAccessKind.Public)
        ]);
}
