using ServiceMarketplace.Contracts.Security;

namespace ServiceMarketplace.Identity.Application;

public static class AccessRoleCatalog
{
    public static string[] NormalizeRoles(IEnumerable<string> roles)
    {
        return roles
            .Where(role => !string.IsNullOrWhiteSpace(role))
            .Select(role => role.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(role => role, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public static string[] BuildPermissions(IEnumerable<string> roles)
    {
        var normalizedRoles = NormalizeRoles(roles);
        var permissions = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var role in normalizedRoles)
        {
            if (string.Equals(role, SystemRoles.PlatformAdmin, StringComparison.OrdinalIgnoreCase))
            {
                permissions.Add(SystemPermissions.AccessAdminSurface);
                permissions.Add(SystemPermissions.AccessCustomerSurface);
                permissions.Add(SystemPermissions.AccessProfessionalSurface);
                permissions.Add(SystemPermissions.ManageSupportCases);
                permissions.Add(SystemPermissions.ManagePayouts);
                permissions.Add(SystemPermissions.ManageIdentityRoles);
                permissions.Add(SystemPermissions.ManageIdentitySessions);
                permissions.Add(SystemPermissions.ManagePartyProfiles);
            }

            if (string.Equals(role, SystemRoles.SupportAgent, StringComparison.OrdinalIgnoreCase))
            {
                permissions.Add(SystemPermissions.AccessAdminSurface);
                permissions.Add(SystemPermissions.ManageSupportCases);
            }

            if (string.Equals(role, SystemRoles.Moderator, StringComparison.OrdinalIgnoreCase))
            {
                permissions.Add(SystemPermissions.AccessAdminSurface);
                permissions.Add(SystemPermissions.ManagePartyProfiles);
            }

            if (string.Equals(role, SystemRoles.FinanceOperator, StringComparison.OrdinalIgnoreCase))
            {
                permissions.Add(SystemPermissions.AccessAdminSurface);
                permissions.Add(SystemPermissions.ManagePayouts);
            }

            if (string.Equals(role, SystemRoles.Customer, StringComparison.OrdinalIgnoreCase))
            {
                permissions.Add(SystemPermissions.AccessCustomerSurface);
            }

            if (string.Equals(role, SystemRoles.Professional, StringComparison.OrdinalIgnoreCase) || string.Equals(role, SystemRoles.ProviderManager, StringComparison.OrdinalIgnoreCase))
            {
                permissions.Add(SystemPermissions.AccessProfessionalSurface);
                permissions.Add(SystemPermissions.ManagePartyProfiles);
            }
        }

        return permissions.OrderBy(value => value, StringComparer.OrdinalIgnoreCase).ToArray();
    }
}
