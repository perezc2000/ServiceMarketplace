using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.Parties.Domain;

public sealed class User
{
    private User(string id, string email, string normalizedEmail, string displayName, UserStatus status, DateTime createdUtc, DateTime updatedUtc, string? suspensionReason)
    {
        Id = id;
        Email = email;
        NormalizedEmail = normalizedEmail;
        DisplayName = displayName;
        Status = status;
        CreatedUtc = createdUtc;
        UpdatedUtc = updatedUtc;
        SuspensionReason = suspensionReason;
    }

    public string Id { get; }
    public string Email { get; private set; }
    public string NormalizedEmail { get; private set; }
    public string DisplayName { get; private set; }
    public UserStatus Status { get; private set; }
    public DateTime CreatedUtc { get; }
    public DateTime UpdatedUtc { get; private set; }
    public string? SuspensionReason { get; private set; }

    public static Result<User> Create(string id, string email, string displayName, DateTime createdUtc)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return Result<User>.Failure(new Error("parties.user.id_required", "User id is required."));
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            return Result<User>.Failure(new Error("parties.user.email_required", "Email is required."));
        }

        if (string.IsNullOrWhiteSpace(displayName))
        {
            return Result<User>.Failure(new Error("parties.user.display_name_required", "Display name is required."));
        }

        if (createdUtc.Kind != DateTimeKind.Utc)
        {
            return Result<User>.Failure(new Error("parties.user.created_utc_required", "User timestamps must use UTC."));
        }

        var normalizedEmail = NormalizeEmail(email);
        if (normalizedEmail is null)
        {
            return Result<User>.Failure(new Error("parties.user.email_invalid", "A valid email address is required."));
        }

        return Result<User>.Success(new User(id.Trim(), email.Trim(), normalizedEmail, displayName.Trim(), UserStatus.Active, createdUtc, createdUtc, null));
    }

    public Result Rename(string displayName, DateTime updatedUtc)
    {
        if (string.IsNullOrWhiteSpace(displayName))
        {
            return Result.Failure(new Error("parties.user.display_name_required", "Display name is required."));
        }

        if (updatedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("parties.user.updated_utc_required", "User updates must use UTC."));
        }

        DisplayName = displayName.Trim();
        UpdatedUtc = updatedUtc;
        return Result.Success();
    }

    public Result ChangeEmail(string email, DateTime updatedUtc)
    {
        if (updatedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("parties.user.updated_utc_required", "User updates must use UTC."));
        }

        var normalizedEmail = NormalizeEmail(email);
        if (normalizedEmail is null)
        {
            return Result.Failure(new Error("parties.user.email_invalid", "A valid email address is required."));
        }

        Email = email.Trim();
        NormalizedEmail = normalizedEmail;
        UpdatedUtc = updatedUtc;
        return Result.Success();
    }

    public Result Suspend(string reason, DateTime updatedUtc)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            return Result.Failure(new Error("parties.user.suspension_reason_required", "A suspension reason is required."));
        }

        if (updatedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("parties.user.updated_utc_required", "User updates must use UTC."));
        }

        Status = UserStatus.Suspended;
        SuspensionReason = reason.Trim();
        UpdatedUtc = updatedUtc;
        return Result.Success();
    }

    public Result Activate(DateTime updatedUtc)
    {
        if (updatedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("parties.user.updated_utc_required", "User updates must use UTC."));
        }

        Status = UserStatus.Active;
        SuspensionReason = null;
        UpdatedUtc = updatedUtc;
        return Result.Success();
    }

    public Result Archive(DateTime updatedUtc)
    {
        if (updatedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("parties.user.updated_utc_required", "User updates must use UTC."));
        }

        Status = UserStatus.Archived;
        UpdatedUtc = updatedUtc;
        return Result.Success();
    }

    private static string? NormalizeEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return null;
        }

        var trimmed = email.Trim();
        var separatorIndex = trimmed.IndexOf('@');
        if (separatorIndex <= 0 || separatorIndex == trimmed.Length - 1)
        {
            return null;
        }

        return trimmed.ToUpperInvariant();
    }
}

public enum UserStatus
{
    Active = 1,
    Suspended = 2,
    Archived = 3
}
