using System.Collections.Concurrent;
using ServiceMarketplace.Identity.Application.Abstractions;
using ServiceMarketplace.Identity.Domain;

namespace ServiceMarketplace.Identity.Infrastructure.Persistence;

public sealed class InMemoryAccessAccountRepository : IAccessAccountRepository
{
    private readonly ConcurrentDictionary<string, AccessAccount> accountsByUserId = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, string> userIdsByNormalizedEmail = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, string> userIdsByEmailVerificationToken = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, string> userIdsByPasswordResetToken = new(StringComparer.OrdinalIgnoreCase);

    public Task<AccessAccount?> GetByUserIdAsync(string userId, CancellationToken cancellationToken)
        => Task.FromResult(accountsByUserId.TryGetValue(userId, out var account) ? account : null);

    public Task<AccessAccount?> GetByNormalizedEmailAsync(string normalizedEmail, CancellationToken cancellationToken)
        => Task.FromResult(userIdsByNormalizedEmail.TryGetValue(normalizedEmail.Trim().ToUpperInvariant(), out var userId) && accountsByUserId.TryGetValue(userId, out var account) ? account : null);

    public Task<AccessAccount?> GetByEmailVerificationTokenAsync(string token, CancellationToken cancellationToken)
        => Task.FromResult(userIdsByEmailVerificationToken.TryGetValue(token.Trim(), out var userId) && accountsByUserId.TryGetValue(userId, out var account) ? account : null);

    public Task<AccessAccount?> GetByPasswordResetTokenAsync(string token, CancellationToken cancellationToken)
        => Task.FromResult(userIdsByPasswordResetToken.TryGetValue(token.Trim(), out var userId) && accountsByUserId.TryGetValue(userId, out var account) ? account : null);

    public Task SaveAsync(AccessAccount account, CancellationToken cancellationToken)
    {
        accountsByUserId[account.UserId] = account;
        userIdsByNormalizedEmail[account.NormalizedEmail] = account.UserId;

        RemoveStaleMappings(userIdsByEmailVerificationToken, account.UserId);
        if (!string.IsNullOrWhiteSpace(account.PendingEmailVerificationToken))
        {
            userIdsByEmailVerificationToken[account.PendingEmailVerificationToken] = account.UserId;
        }

        RemoveStaleMappings(userIdsByPasswordResetToken, account.UserId);
        if (!string.IsNullOrWhiteSpace(account.PendingPasswordResetToken))
        {
            userIdsByPasswordResetToken[account.PendingPasswordResetToken] = account.UserId;
        }

        return Task.CompletedTask;
    }

    private static void RemoveStaleMappings(ConcurrentDictionary<string, string> map, string userId)
    {
        foreach (var entry in map.Where(entry => string.Equals(entry.Value, userId, StringComparison.OrdinalIgnoreCase)).ToArray())
        {
            map.TryRemove(entry.Key, out _);
        }
    }
}

public sealed class InMemoryAccessSessionRepository : IAccessSessionRepository
{
    private readonly ConcurrentDictionary<string, AccessSession> sessionsById = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, string> sessionIdsByAccessToken = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, string> sessionIdsByRefreshToken = new(StringComparer.OrdinalIgnoreCase);

    public Task<AccessSession?> GetByAccessTokenAsync(string accessToken, CancellationToken cancellationToken)
        => Task.FromResult(sessionIdsByAccessToken.TryGetValue(accessToken.Trim(), out var sessionId) && sessionsById.TryGetValue(sessionId, out var session) ? session : null);

    public Task<AccessSession?> GetByRefreshTokenAsync(string refreshToken, CancellationToken cancellationToken)
        => Task.FromResult(sessionIdsByRefreshToken.TryGetValue(refreshToken.Trim(), out var sessionId) && sessionsById.TryGetValue(sessionId, out var session) ? session : null);

    public Task SaveAsync(AccessSession session, CancellationToken cancellationToken)
    {
        sessionsById[session.Id] = session;
        RemoveStaleMappings(sessionIdsByAccessToken, session.Id);
        RemoveStaleMappings(sessionIdsByRefreshToken, session.Id);
        sessionIdsByAccessToken[session.AccessToken] = session.Id;
        sessionIdsByRefreshToken[session.RefreshToken] = session.Id;
        return Task.CompletedTask;
    }

    private static void RemoveStaleMappings(ConcurrentDictionary<string, string> map, string sessionId)
    {
        foreach (var entry in map.Where(entry => string.Equals(entry.Value, sessionId, StringComparison.OrdinalIgnoreCase)).ToArray())
        {
            map.TryRemove(entry.Key, out _);
        }
    }
}
