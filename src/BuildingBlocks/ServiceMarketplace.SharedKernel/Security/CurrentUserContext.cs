namespace ServiceMarketplace.SharedKernel.Security;

public sealed record CurrentUserContext(
    bool IsAuthenticated,
    string? UserId,
    string? Name,
    IReadOnlyCollection<string> Roles,
    IReadOnlyCollection<string> Permissions)
{
    public static CurrentUserContext Anonymous { get; } = new(false, null, null, Array.Empty<string>(), Array.Empty<string>());

    public bool IsInRole(string role)
        => Roles.Contains(role, StringComparer.OrdinalIgnoreCase);

    public bool HasPermission(string permission)
        => Permissions.Contains(permission, StringComparer.OrdinalIgnoreCase);
}
