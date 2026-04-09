using MongoDB.Driver;
using ServiceMarketplace.Identity.Application.Abstractions;
using ServiceMarketplace.Identity.Domain;

namespace ServiceMarketplace.Identity.Infrastructure.Persistence;

public sealed class MongoAccessAccountRepository(IdentityMongoContext mongoContext) : IAccessAccountRepository
{
    private IMongoCollection<AccessAccountDocument> Collection => mongoContext.Database.GetCollection<AccessAccountDocument>(IdentityMongoSchema.AccessAccounts(mongoContext.Options.CollectionPrefix));

    public async Task<AccessAccount?> GetByUserIdAsync(string userId, CancellationToken cancellationToken)
        => MapOrDefault(await Collection.Find(document => document.UserId == userId).FirstOrDefaultAsync(cancellationToken));

    public async Task<AccessAccount?> GetByNormalizedEmailAsync(string normalizedEmail, CancellationToken cancellationToken)
        => MapOrDefault(await Collection.Find(document => document.NormalizedEmail == normalizedEmail.Trim().ToUpperInvariant()).FirstOrDefaultAsync(cancellationToken));

    public async Task<AccessAccount?> GetByEmailVerificationTokenAsync(string token, CancellationToken cancellationToken)
        => MapOrDefault(await Collection.Find(document => document.PendingEmailVerificationToken == token).FirstOrDefaultAsync(cancellationToken));

    public async Task<AccessAccount?> GetByPasswordResetTokenAsync(string token, CancellationToken cancellationToken)
        => MapOrDefault(await Collection.Find(document => document.PendingPasswordResetToken == token).FirstOrDefaultAsync(cancellationToken));

    public Task SaveAsync(AccessAccount account, CancellationToken cancellationToken)
        => Collection.ReplaceOneAsync(document => document.UserId == account.UserId, Map(account), new ReplaceOptions { IsUpsert = true }, cancellationToken);

    private static AccessAccount? MapOrDefault(AccessAccountDocument? document) => document is null ? null : Map(document);

    private static AccessAccount Map(AccessAccountDocument document)
    {
        var createResult = AccessAccount.Create(document.UserId, document.Email, document.PasswordHash, document.Roles, document.Permissions, EnsureUtc(document.CreatedUtc));
        var account = createResult.Value!;
        account.AssignRoles(document.Roles, document.Permissions, EnsureUtc(document.UpdatedUtc));
        if (document.Status == AccessAccountStatus.Suspended)
        {
            account.Suspend(EnsureUtc(document.UpdatedUtc));
        }
        else
        {
            account.Activate(EnsureUtc(document.UpdatedUtc));
        }

        if (document.PendingEmailVerificationToken is not null && document.PendingEmailVerificationExpiresUtc.HasValue)
        {
            account.RequestEmailVerification(document.PendingEmailVerificationToken, EnsureUtc(document.PendingEmailVerificationExpiresUtc.Value), EnsureUtc(document.UpdatedUtc));
        }

        if (document.EmailVerified && document.EmailVerifiedUtc.HasValue)
        {
            account.ConfirmEmail(EnsureUtc(document.EmailVerifiedUtc.Value));
        }

        if (document.PendingPasswordResetToken is not null && document.PendingPasswordResetExpiresUtc.HasValue)
        {
            account.RequestPasswordReset(document.PendingPasswordResetToken, EnsureUtc(document.PendingPasswordResetExpiresUtc.Value), EnsureUtc(document.UpdatedUtc));
        }

        if (document.LastLoginUtc.HasValue)
        {
            account.RecordLogin(EnsureUtc(document.LastLoginUtc.Value));
        }

        return account;
    }

    private static AccessAccountDocument Map(AccessAccount account) => new()
    {
        UserId = account.UserId,
        Email = account.Email,
        NormalizedEmail = account.NormalizedEmail,
        PasswordHash = account.PasswordHash,
        Roles = account.Roles.ToList(),
        Permissions = account.Permissions.ToList(),
        Status = account.Status,
        EmailVerified = account.EmailVerified,
        CreatedUtc = EnsureUtc(account.CreatedUtc),
        UpdatedUtc = EnsureUtc(account.UpdatedUtc),
        EmailVerifiedUtc = account.EmailVerifiedUtc,
        LastLoginUtc = account.LastLoginUtc,
        PendingEmailVerificationToken = account.PendingEmailVerificationToken,
        PendingEmailVerificationExpiresUtc = account.PendingEmailVerificationExpiresUtc,
        PendingPasswordResetToken = account.PendingPasswordResetToken,
        PendingPasswordResetExpiresUtc = account.PendingPasswordResetExpiresUtc
    };

    private static DateTime EnsureUtc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}

public sealed class MongoAccessSessionRepository(IdentityMongoContext mongoContext) : IAccessSessionRepository
{
    private IMongoCollection<AccessSessionDocument> Collection => mongoContext.Database.GetCollection<AccessSessionDocument>(IdentityMongoSchema.AccessSessions(mongoContext.Options.CollectionPrefix));

    public async Task<AccessSession?> GetByAccessTokenAsync(string accessToken, CancellationToken cancellationToken)
        => MapOrDefault(await Collection.Find(document => document.AccessToken == accessToken).FirstOrDefaultAsync(cancellationToken));

    public async Task<AccessSession?> GetByRefreshTokenAsync(string refreshToken, CancellationToken cancellationToken)
        => MapOrDefault(await Collection.Find(document => document.RefreshToken == refreshToken).FirstOrDefaultAsync(cancellationToken));

    public Task SaveAsync(AccessSession session, CancellationToken cancellationToken)
        => Collection.ReplaceOneAsync(document => document.Id == session.Id, Map(session), new ReplaceOptions { IsUpsert = true }, cancellationToken);

    private static AccessSession? MapOrDefault(AccessSessionDocument? document) => document is null ? null : Map(document);

    private static AccessSession Map(AccessSessionDocument document)
    {
        var createResult = AccessSession.Create(document.Id, document.UserId, document.AccessToken, document.RefreshToken, EnsureUtc(document.AccessTokenExpiresUtc), EnsureUtc(document.RefreshTokenExpiresUtc), EnsureUtc(document.CreatedUtc));
        var session = createResult.Value!;
        if (document.Status == AccessSessionStatus.Revoked && document.RevokedUtc.HasValue)
        {
            session.Revoke(EnsureUtc(document.RevokedUtc.Value));
        }
        else if (!string.Equals(document.AccessToken, session.AccessToken, StringComparison.Ordinal) || !string.Equals(document.RefreshToken, session.RefreshToken, StringComparison.Ordinal) || document.AccessTokenExpiresUtc != session.AccessTokenExpiresUtc || document.RefreshTokenExpiresUtc != session.RefreshTokenExpiresUtc)
        {
            session.Refresh(document.AccessToken, document.RefreshToken, EnsureUtc(document.AccessTokenExpiresUtc), EnsureUtc(document.RefreshTokenExpiresUtc), EnsureUtc(document.UpdatedUtc));
        }

        return session;
    }

    private static AccessSessionDocument Map(AccessSession session) => new()
    {
        Id = session.Id,
        UserId = session.UserId,
        AccessToken = session.AccessToken,
        RefreshToken = session.RefreshToken,
        AccessTokenExpiresUtc = EnsureUtc(session.AccessTokenExpiresUtc),
        RefreshTokenExpiresUtc = EnsureUtc(session.RefreshTokenExpiresUtc),
        Status = session.Status,
        CreatedUtc = EnsureUtc(session.CreatedUtc),
        UpdatedUtc = EnsureUtc(session.UpdatedUtc),
        RevokedUtc = session.RevokedUtc
    };

    private static DateTime EnsureUtc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}
