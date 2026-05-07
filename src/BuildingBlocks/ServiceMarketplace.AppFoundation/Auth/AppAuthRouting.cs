using System.Security.Claims;
using ServiceMarketplace.Contracts.Security;

namespace ServiceMarketplace.AppFoundation.Auth;

public static class AppAuthRouting
{
    public static AppRouteRule ResolveRule(string currentPath, IReadOnlyCollection<AppRouteRule> rules)
    {
        var normalized = NormalizePath(currentPath);

        foreach (var rule in rules)
        {
            var pattern = NormalizePath(rule.Pattern);
            var isMatch = rule.MatchPrefix
                ? normalized.StartsWith(pattern, StringComparison.OrdinalIgnoreCase)
                : string.Equals(normalized, pattern, StringComparison.OrdinalIgnoreCase);

            if (isMatch)
            {
                return rule;
            }
        }

        return new AppRouteRule(normalized, AppRouteAccessKind.Public);
    }

    public static string NormalizePath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return "/";
        }

        var candidate = path.Trim();
        var queryIndex = candidate.IndexOf('?');
        if (queryIndex >= 0)
        {
            candidate = candidate[..queryIndex];
        }

        var hashIndex = candidate.IndexOf('#');
        if (hashIndex >= 0)
        {
            candidate = candidate[..hashIndex];
        }

        candidate = "/" + candidate.TrimStart('/');
        return string.IsNullOrWhiteSpace(candidate) ? "/" : candidate;
    }

    public static bool IsLocalReturnUrl(string? returnUrl)
    {
        if (string.IsNullOrWhiteSpace(returnUrl))
        {
            return false;
        }

        if (!returnUrl.StartsWith('/'))
        {
            return false;
        }

        return !returnUrl.StartsWith("//", StringComparison.Ordinal);
    }

    public static string BuildLoginRedirect(string loginPath, string returnUrl, string? message = null)
    {
        var parts = new List<string>();
        if (IsLocalReturnUrl(returnUrl))
        {
            parts.Add($"returnUrl={Uri.EscapeDataString(returnUrl)}");
        }

        if (!string.IsNullOrWhiteSpace(message))
        {
            parts.Add($"message={Uri.EscapeDataString(message)}");
        }

        return parts.Count == 0
            ? loginPath
            : $"{loginPath}?{string.Join("&", parts)}";
    }

    public static string ResolvePostAuthDestination(string? returnUrl, string fallbackPath)
        => IsLocalReturnUrl(returnUrl) ? returnUrl! : fallbackPath;

    public static bool UserHasAnyRole(ClaimsPrincipal user, IReadOnlyCollection<string> allowedRoles)
    {
        if (allowedRoles.Count == 0)
        {
            return true;
        }

        var roles = user.FindAll(ClaimTypes.Role).Select(claim => claim.Value).ToArray();
        if (roles.Contains(SystemRoles.PlatformAdmin, StringComparer.OrdinalIgnoreCase))
        {
            return true;
        }

        return roles.Any(current => allowedRoles.Contains(current, StringComparer.OrdinalIgnoreCase));
    }
}
