using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using ServiceMarketplace.Identity.Domain;
using ServiceMarketplace.SharedKernel.Diagnostics;

namespace ServiceMarketplace.Identity.Infrastructure.Persistence;

public static class IdentityMongoSchema
{
    public static string AccessAccounts(string prefix) => $"{prefix}_access_accounts";
    public static string AccessSessions(string prefix) => $"{prefix}_access_sessions";
    public static string BootstrapState(string prefix) => $"{prefix}_bootstrap_state";

    public static IReadOnlyCollection<CreateIndexModel<AccessAccountDocument>> BuildAccessAccountIndexes() =>
    [
        new CreateIndexModel<AccessAccountDocument>(Builders<AccessAccountDocument>.IndexKeys.Ascending(document => document.NormalizedEmail), new CreateIndexOptions<AccessAccountDocument> { Unique = true, Name = "ux_identity_access_accounts_normalized_email" }),
        new CreateIndexModel<AccessAccountDocument>(
            Builders<AccessAccountDocument>.IndexKeys.Ascending(document => document.PendingEmailVerificationToken),
            new CreateIndexOptions<AccessAccountDocument>
            {
                Unique = true,
                Name = "ux_identity_access_accounts_email_verification_token",
                PartialFilterExpression = Builders<AccessAccountDocument>.Filter.Type(document => document.PendingEmailVerificationToken, BsonType.String)
            }),
        new CreateIndexModel<AccessAccountDocument>(
            Builders<AccessAccountDocument>.IndexKeys.Ascending(document => document.PendingPasswordResetToken),
            new CreateIndexOptions<AccessAccountDocument>
            {
                Unique = true,
                Name = "ux_identity_access_accounts_password_reset_token",
                PartialFilterExpression = Builders<AccessAccountDocument>.Filter.Type(document => document.PendingPasswordResetToken, BsonType.String)
            }),
        new CreateIndexModel<AccessAccountDocument>(Builders<AccessAccountDocument>.IndexKeys.Ascending("Roles").Ascending(document => document.Status), new CreateIndexOptions<AccessAccountDocument> { Name = "ix_identity_access_accounts_roles_status" })
    ];

    public static IReadOnlyCollection<CreateIndexModel<AccessSessionDocument>> BuildAccessSessionIndexes() =>
    [
        new CreateIndexModel<AccessSessionDocument>(Builders<AccessSessionDocument>.IndexKeys.Ascending(document => document.AccessToken), new CreateIndexOptions<AccessSessionDocument> { Unique = true, Name = "ux_identity_access_sessions_access_token" }),
        new CreateIndexModel<AccessSessionDocument>(Builders<AccessSessionDocument>.IndexKeys.Ascending(document => document.RefreshToken), new CreateIndexOptions<AccessSessionDocument> { Unique = true, Name = "ux_identity_access_sessions_refresh_token" }),
        new CreateIndexModel<AccessSessionDocument>(Builders<AccessSessionDocument>.IndexKeys.Ascending(document => document.UserId).Ascending(document => document.Status).Descending(document => document.AccessTokenExpiresUtc), new CreateIndexOptions<AccessSessionDocument> { Name = "ix_identity_access_sessions_user_status_access_expires_utc" })
    ];

    public static CreateIndexModel<ModuleBootstrapStateDocument> BuildBootstrapStateIndex(string prefix) =>
        new(Builders<ModuleBootstrapStateDocument>.IndexKeys.Ascending(document => document.ModuleName), new CreateIndexOptions<ModuleBootstrapStateDocument> { Unique = true, Name = $"ux_{prefix}_bootstrap_state_module_name" });
}

public sealed class AccessAccountDocument
{
    [BsonId]
    public string UserId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string NormalizedEmail { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = [];
    public List<string> Permissions { get; set; } = [];
    public AccessAccountStatus Status { get; set; }
    public bool EmailVerified { get; set; }
    public DateTime CreatedUtc { get; set; }
    public DateTime UpdatedUtc { get; set; }
    public DateTime? EmailVerifiedUtc { get; set; }
    public DateTime? LastLoginUtc { get; set; }
    public string? PendingEmailVerificationToken { get; set; }
    public DateTime? PendingEmailVerificationExpiresUtc { get; set; }
    public string? PendingPasswordResetToken { get; set; }
    public DateTime? PendingPasswordResetExpiresUtc { get; set; }
}

public sealed class AccessSessionDocument
{
    [BsonId]
    public string Id { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public DateTime AccessTokenExpiresUtc { get; set; }
    public DateTime RefreshTokenExpiresUtc { get; set; }
    public AccessSessionStatus Status { get; set; }
    public DateTime CreatedUtc { get; set; }
    public DateTime UpdatedUtc { get; set; }
    public DateTime? RevokedUtc { get; set; }
}
