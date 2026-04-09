using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.Identity.Domain;

public sealed class AccessAccount
{
    private readonly HashSet<string> roles = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> permissions = new(StringComparer.OrdinalIgnoreCase);

    private AccessAccount(
        string userId,
        string email,
        string normalizedEmail,
        string passwordHash,
        IEnumerable<string> roles,
        IEnumerable<string> permissions,
        AccessAccountStatus status,
        bool emailVerified,
        DateTime createdUtc,
        DateTime updatedUtc)
    {
        UserId = userId;
        Email = email;
        NormalizedEmail = normalizedEmail;
        PasswordHash = passwordHash;
        this.roles.UnionWith(roles);
        this.permissions.UnionWith(permissions);
        Status = status;
        EmailVerified = emailVerified;
        CreatedUtc = createdUtc;
        UpdatedUtc = updatedUtc;
    }

    public string UserId { get; }
    public string Email { get; }
    public string NormalizedEmail { get; }
    public string PasswordHash { get; private set; }
    public IReadOnlyCollection<string> Roles => roles;
    public IReadOnlyCollection<string> Permissions => permissions;
    public AccessAccountStatus Status { get; private set; }
    public bool EmailVerified { get; private set; }
    public DateTime CreatedUtc { get; }
    public DateTime UpdatedUtc { get; private set; }
    public DateTime? EmailVerifiedUtc { get; private set; }
    public DateTime? LastLoginUtc { get; private set; }
    public string? PendingEmailVerificationToken { get; private set; }
    public DateTime? PendingEmailVerificationExpiresUtc { get; private set; }
    public string? PendingPasswordResetToken { get; private set; }
    public DateTime? PendingPasswordResetExpiresUtc { get; private set; }

    public static Result<AccessAccount> Create(string userId, string email, string passwordHash, IEnumerable<string> roles, IEnumerable<string> permissions, DateTime createdUtc)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Result<AccessAccount>.Failure(new Error("identity.access_account.user_id_required", "User id is required."));
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            return Result<AccessAccount>.Failure(new Error("identity.access_account.email_required", "Email is required."));
        }

        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            return Result<AccessAccount>.Failure(new Error("identity.access_account.password_required", "Password hash is required."));
        }

        if (createdUtc.Kind != DateTimeKind.Utc)
        {
            return Result<AccessAccount>.Failure(new Error("identity.access_account.created_utc_required", "Account timestamps must use UTC."));
        }

        var normalizedEmail = NormalizeEmail(email);
        if (normalizedEmail is null)
        {
            return Result<AccessAccount>.Failure(new Error("identity.access_account.email_invalid", "A valid email address is required."));
        }

        var distinctRoles = roles.Where(role => !string.IsNullOrWhiteSpace(role)).Select(role => role.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (distinctRoles.Length == 0)
        {
            return Result<AccessAccount>.Failure(new Error("identity.access_account.role_required", "At least one role is required."));
        }

        var distinctPermissions = permissions.Where(permission => !string.IsNullOrWhiteSpace(permission)).Select(permission => permission.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        return Result<AccessAccount>.Success(new AccessAccount(userId.Trim(), email.Trim(), normalizedEmail, passwordHash.Trim(), distinctRoles, distinctPermissions, AccessAccountStatus.Active, false, createdUtc, createdUtc));
    }

    public Result AssignRoles(IEnumerable<string> updatedRoles, IEnumerable<string> updatedPermissions, DateTime updatedUtc)
    {
        if (updatedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("identity.access_account.updated_utc_required", "Account updates must use UTC."));
        }

        var distinctRoles = updatedRoles.Where(role => !string.IsNullOrWhiteSpace(role)).Select(role => role.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (distinctRoles.Length == 0)
        {
            return Result.Failure(new Error("identity.access_account.role_required", "At least one role is required."));
        }

        roles.Clear();
        roles.UnionWith(distinctRoles);
        permissions.Clear();
        permissions.UnionWith(updatedPermissions.Where(permission => !string.IsNullOrWhiteSpace(permission)).Select(permission => permission.Trim()));
        UpdatedUtc = updatedUtc;
        return Result.Success();
    }

    public Result ChangePassword(string passwordHash, DateTime updatedUtc)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            return Result.Failure(new Error("identity.access_account.password_required", "Password hash is required."));
        }

        if (updatedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("identity.access_account.updated_utc_required", "Account updates must use UTC."));
        }

        PasswordHash = passwordHash.Trim();
        PendingPasswordResetToken = null;
        PendingPasswordResetExpiresUtc = null;
        UpdatedUtc = updatedUtc;
        return Result.Success();
    }

    public Result RequestEmailVerification(string token, DateTime expiresUtc, DateTime requestedUtc)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return Result.Failure(new Error("identity.access_account.email_token_required", "An email verification token is required."));
        }

        if (requestedUtc.Kind != DateTimeKind.Utc || expiresUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("identity.access_account.email_verification_utc_required", "Email verification timestamps must use UTC."));
        }

        PendingEmailVerificationToken = token.Trim();
        PendingEmailVerificationExpiresUtc = expiresUtc;
        UpdatedUtc = requestedUtc;
        return Result.Success();
    }

    public Result ConfirmEmail(DateTime confirmedUtc)
    {
        if (confirmedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("identity.access_account.email_confirmed_utc_required", "Email verification timestamps must use UTC."));
        }

        EmailVerified = true;
        EmailVerifiedUtc = confirmedUtc;
        PendingEmailVerificationToken = null;
        PendingEmailVerificationExpiresUtc = null;
        UpdatedUtc = confirmedUtc;
        return Result.Success();
    }

    public Result RequestPasswordReset(string token, DateTime expiresUtc, DateTime requestedUtc)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return Result.Failure(new Error("identity.access_account.password_reset_token_required", "A password reset token is required."));
        }

        if (requestedUtc.Kind != DateTimeKind.Utc || expiresUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("identity.access_account.password_reset_utc_required", "Password reset timestamps must use UTC."));
        }

        PendingPasswordResetToken = token.Trim();
        PendingPasswordResetExpiresUtc = expiresUtc;
        UpdatedUtc = requestedUtc;
        return Result.Success();
    }

    public Result RecordLogin(DateTime loginUtc)
    {
        if (loginUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("identity.access_account.login_utc_required", "Login timestamps must use UTC."));
        }

        LastLoginUtc = loginUtc;
        UpdatedUtc = loginUtc;
        return Result.Success();
    }

    public Result Suspend(DateTime suspendedUtc)
    {
        if (suspendedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("identity.access_account.updated_utc_required", "Account updates must use UTC."));
        }

        Status = AccessAccountStatus.Suspended;
        UpdatedUtc = suspendedUtc;
        return Result.Success();
    }

    public Result Activate(DateTime activatedUtc)
    {
        if (activatedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("identity.access_account.updated_utc_required", "Account updates must use UTC."));
        }

        Status = AccessAccountStatus.Active;
        UpdatedUtc = activatedUtc;
        return Result.Success();
    }

    private static string? NormalizeEmail(string email)
    {
        var trimmed = email.Trim();
        var separatorIndex = trimmed.IndexOf('@');
        if (separatorIndex <= 0 || separatorIndex == trimmed.Length - 1)
        {
            return null;
        }

        return trimmed.ToUpperInvariant();
    }
}

public sealed class AccessSession
{
    private AccessSession(string id, string userId, string accessToken, string refreshToken, DateTime accessTokenExpiresUtc, DateTime refreshTokenExpiresUtc, AccessSessionStatus status, DateTime createdUtc, DateTime updatedUtc, DateTime? revokedUtc)
    {
        Id = id;
        UserId = userId;
        AccessToken = accessToken;
        RefreshToken = refreshToken;
        AccessTokenExpiresUtc = accessTokenExpiresUtc;
        RefreshTokenExpiresUtc = refreshTokenExpiresUtc;
        Status = status;
        CreatedUtc = createdUtc;
        UpdatedUtc = updatedUtc;
        RevokedUtc = revokedUtc;
    }

    public string Id { get; }
    public string UserId { get; }
    public string AccessToken { get; private set; }
    public string RefreshToken { get; private set; }
    public DateTime AccessTokenExpiresUtc { get; private set; }
    public DateTime RefreshTokenExpiresUtc { get; private set; }
    public AccessSessionStatus Status { get; private set; }
    public DateTime CreatedUtc { get; }
    public DateTime UpdatedUtc { get; private set; }
    public DateTime? RevokedUtc { get; private set; }

    public static Result<AccessSession> Create(string id, string userId, string accessToken, string refreshToken, DateTime accessTokenExpiresUtc, DateTime refreshTokenExpiresUtc, DateTime createdUtc)
    {
        if (new[] { id, userId, accessToken, refreshToken }.Any(string.IsNullOrWhiteSpace))
        {
            return Result<AccessSession>.Failure(new Error("identity.access_session.required", "Session metadata is incomplete."));
        }

        if (createdUtc.Kind != DateTimeKind.Utc || accessTokenExpiresUtc.Kind != DateTimeKind.Utc || refreshTokenExpiresUtc.Kind != DateTimeKind.Utc)
        {
            return Result<AccessSession>.Failure(new Error("identity.access_session.utc_required", "Session timestamps must use UTC."));
        }

        if (accessTokenExpiresUtc <= createdUtc || refreshTokenExpiresUtc <= accessTokenExpiresUtc)
        {
            return Result<AccessSession>.Failure(new Error("identity.access_session.expiry_invalid", "Session expiry values are invalid."));
        }

        return Result<AccessSession>.Success(new AccessSession(id.Trim(), userId.Trim(), accessToken.Trim(), refreshToken.Trim(), accessTokenExpiresUtc, refreshTokenExpiresUtc, AccessSessionStatus.Active, createdUtc, createdUtc, null));
    }

    public Result Refresh(string accessToken, string refreshToken, DateTime accessTokenExpiresUtc, DateTime refreshTokenExpiresUtc, DateTime refreshedUtc)
    {
        if (new[] { accessToken, refreshToken }.Any(string.IsNullOrWhiteSpace))
        {
            return Result.Failure(new Error("identity.access_session.token_required", "Session refresh tokens are required."));
        }

        if (refreshedUtc.Kind != DateTimeKind.Utc || accessTokenExpiresUtc.Kind != DateTimeKind.Utc || refreshTokenExpiresUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("identity.access_session.utc_required", "Session timestamps must use UTC."));
        }

        if (Status != AccessSessionStatus.Active)
        {
            return Result.Failure(new Error("identity.access_session.inactive", "Only active sessions can be refreshed."));
        }

        AccessToken = accessToken.Trim();
        RefreshToken = refreshToken.Trim();
        AccessTokenExpiresUtc = accessTokenExpiresUtc;
        RefreshTokenExpiresUtc = refreshTokenExpiresUtc;
        UpdatedUtc = refreshedUtc;
        return Result.Success();
    }

    public Result Revoke(DateTime revokedUtc)
    {
        if (revokedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("identity.access_session.revoked_utc_required", "Session revocation timestamps must use UTC."));
        }

        Status = AccessSessionStatus.Revoked;
        RevokedUtc = revokedUtc;
        UpdatedUtc = revokedUtc;
        return Result.Success();
    }

    public bool IsAccessTokenActive(DateTime utcNow)
        => Status == AccessSessionStatus.Active && utcNow <= AccessTokenExpiresUtc;

    public bool IsRefreshTokenActive(DateTime utcNow)
        => Status == AccessSessionStatus.Active && utcNow <= RefreshTokenExpiresUtc;
}

public enum AccessAccountStatus
{
    Active = 1,
    Suspended = 2
}

public enum AccessSessionStatus
{
    Active = 1,
    Revoked = 2
}
