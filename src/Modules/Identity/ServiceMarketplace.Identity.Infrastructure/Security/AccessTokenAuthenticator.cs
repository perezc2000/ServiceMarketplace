using ServiceMarketplace.Identity.Application.Abstractions;
using ServiceMarketplace.Identity.Domain;
using ServiceMarketplace.SharedKernel.Security;

namespace ServiceMarketplace.Identity.Infrastructure.Security;

public sealed class AccessTokenAuthenticator(IAccessSessionRepository accessSessionRepository, IAccessAccountRepository accessAccountRepository, TimeProvider timeProvider) : IAccessTokenAuthenticator
{
    public async Task<CurrentUserContext?> AuthenticateAsync(string accessToken, CancellationToken cancellationToken)
    {
        var session = await accessSessionRepository.GetByAccessTokenAsync(accessToken, cancellationToken);
        if (session is null || !session.IsAccessTokenActive(timeProvider.GetUtcNow().UtcDateTime))
        {
            return null;
        }

        var account = await accessAccountRepository.GetByUserIdAsync(session.UserId, cancellationToken);
        if (account is null || account.Status != AccessAccountStatus.Active)
        {
            return null;
        }

        return new CurrentUserContext(true, account.UserId, account.Email, account.Roles.ToArray(), account.Permissions.ToArray());
    }
}
