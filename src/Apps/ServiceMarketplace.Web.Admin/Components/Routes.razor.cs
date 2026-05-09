using ServiceMarketplace.AppFoundation.Auth;
using ServiceMarketplace.Contracts.Security;

namespace ServiceMarketplace.Web.Admin.Components;

public partial class Routes
{
    private static readonly AppSurfaceAuthConfiguration Surface = new(
        "admin-web",
        "/",
        "/login",
        null,
        [SystemRoles.PlatformAdmin, SystemRoles.SupportAgent, SystemRoles.Moderator, SystemRoles.FinanceOperator],
        [
            new("/", AppRouteAccessKind.Public),
            new("/login", AppRouteAccessKind.AnonOnly),
            new("/bootstrap", AppRouteAccessKind.AnonOnly),
            new("/providers/reviews", AppRouteAccessKind.SurfaceProtected, [SystemRoles.PlatformAdmin, SystemRoles.SupportAgent, SystemRoles.Moderator, SystemRoles.FinanceOperator], true),
            new("/taxonomy", AppRouteAccessKind.SurfaceProtected, [SystemRoles.PlatformAdmin, SystemRoles.SupportAgent, SystemRoles.Moderator, SystemRoles.FinanceOperator], true),
            new("/bookings", AppRouteAccessKind.SurfaceProtected, [SystemRoles.PlatformAdmin, SystemRoles.SupportAgent, SystemRoles.Moderator, SystemRoles.FinanceOperator], true),
            new("/account", AppRouteAccessKind.SurfaceProtected, [SystemRoles.PlatformAdmin, SystemRoles.SupportAgent, SystemRoles.Moderator, SystemRoles.FinanceOperator]),
            new("/forbidden", AppRouteAccessKind.Public),
            new("/not-found", AppRouteAccessKind.Public),
            new("/Error", AppRouteAccessKind.Public)
        ]);
}
