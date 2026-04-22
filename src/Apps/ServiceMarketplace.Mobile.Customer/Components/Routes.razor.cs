using ServiceMarketplace.AppFoundation.Auth;
using ServiceMarketplace.Contracts.Security;

namespace ServiceMarketplace.Mobile.Customer.Components;

public partial class Routes
{
    private static readonly AppSurfaceAuthConfiguration Surface = new(
        "customer-mobile",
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
            new("/not-found", AppRouteAccessKind.Public)
        ]);
}
