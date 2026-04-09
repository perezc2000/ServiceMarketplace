using ServiceMarketplace.Identity.Domain;

namespace ServiceMarketplace.Identity.Application.Abstractions;

public interface IAccessAccountRepository
{
    Task<AccessAccount?> GetByUserIdAsync(string userId, CancellationToken cancellationToken);
    Task<AccessAccount?> GetByNormalizedEmailAsync(string normalizedEmail, CancellationToken cancellationToken);
    Task<AccessAccount?> GetByEmailVerificationTokenAsync(string token, CancellationToken cancellationToken);
    Task<AccessAccount?> GetByPasswordResetTokenAsync(string token, CancellationToken cancellationToken);
    Task SaveAsync(AccessAccount account, CancellationToken cancellationToken);
}

public interface IAccessSessionRepository
{
    Task<AccessSession?> GetByAccessTokenAsync(string accessToken, CancellationToken cancellationToken);
    Task<AccessSession?> GetByRefreshTokenAsync(string refreshToken, CancellationToken cancellationToken);
    Task SaveAsync(AccessSession session, CancellationToken cancellationToken);
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string passwordHash);
}

public interface IAccessTokenFactory
{
    string CreateToken();
}
