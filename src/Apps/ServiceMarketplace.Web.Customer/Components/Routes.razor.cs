using ServiceMarketplace.AppFoundation.Auth;
using ServiceMarketplace.Contracts.Security;

namespace ServiceMarketplace.Web.Customer.Components;

public partial class Routes
{
    private static readonly AppSurfaceAuthConfiguration Surface = new(
        "customer-web",
        "/",
        "/login",
        "/register",
        [SystemRoles.Customer],
        [
            new("/", AppRouteAccessKind.Public),
            new("/discover", AppRouteAccessKind.Public, MatchPrefix: true),
            new("/providers", AppRouteAccessKind.Public, MatchPrefix: true),
            new("/login", AppRouteAccessKind.AnonOnly),
            new("/register", AppRouteAccessKind.AnonOnly),
            new("/quotes", AppRouteAccessKind.SurfaceProtected, [SystemRoles.Customer], true),
            new("/bookings", AppRouteAccessKind.SurfaceProtected, [SystemRoles.Customer], true),
            new("/account", AppRouteAccessKind.SurfaceProtected, [SystemRoles.Customer]),
            new("/forbidden", AppRouteAccessKind.Public),
            new("/not-found", AppRouteAccessKind.Public),
            new("/Error", AppRouteAccessKind.Public)
        ]);
}
