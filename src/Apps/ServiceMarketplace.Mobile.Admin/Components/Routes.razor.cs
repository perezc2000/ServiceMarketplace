using ServiceMarketplace.AppFoundation.Auth;
using ServiceMarketplace.Contracts.Security;

namespace ServiceMarketplace.Mobile.Admin.Components;

public partial class Routes
{
    private static readonly AppSurfaceAuthConfiguration Surface = new(
        "admin-mobile",
        "/",
        "/login",
        null,
        [SystemRoles.PlatformAdmin, SystemRoles.SupportAgent, SystemRoles.Moderator, SystemRoles.FinanceOperator],
        [
            new("/", AppRouteAccessKind.Public),
            new("/login", AppRouteAccessKind.AnonOnly),
            new("/providers/reviews", AppRouteAccessKind.SurfaceProtected, [SystemRoles.PlatformAdmin, SystemRoles.SupportAgent, SystemRoles.Moderator, SystemRoles.FinanceOperator], true),
            new("/taxonomy", AppRouteAccessKind.SurfaceProtected, [SystemRoles.PlatformAdmin, SystemRoles.SupportAgent, SystemRoles.Moderator, SystemRoles.FinanceOperator], true),
            new("/bookings", AppRouteAccessKind.SurfaceProtected, [SystemRoles.PlatformAdmin, SystemRoles.SupportAgent, SystemRoles.Moderator, SystemRoles.FinanceOperator], true),
            new("/account", AppRouteAccessKind.SurfaceProtected, [SystemRoles.PlatformAdmin, SystemRoles.SupportAgent, SystemRoles.Moderator, SystemRoles.FinanceOperator]),
            new("/not-found", AppRouteAccessKind.Public)
        ]);
}
