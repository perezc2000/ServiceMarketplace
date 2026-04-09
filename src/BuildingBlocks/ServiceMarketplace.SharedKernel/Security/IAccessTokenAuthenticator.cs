namespace ServiceMarketplace.SharedKernel.Security;

public interface IAccessTokenAuthenticator
{
    Task<CurrentUserContext?> AuthenticateAsync(string accessToken, CancellationToken cancellationToken);
}
