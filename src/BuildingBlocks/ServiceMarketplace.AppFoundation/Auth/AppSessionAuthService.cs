using ServiceMarketplace.Contracts.Identity;
using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.AppFoundation.Auth;

public sealed class AppSessionAuthService(
    AppAuthApiClient authApiClient,
    AppAuthSessionStore sessionStore,
    AppAuthBootstrapService authBootstrapService)
{
    public async Task<Result<AppAuthSession>> LoginAsync(
        LoginRequest request,
        IReadOnlyCollection<string> allowedRoles,
        CancellationToken cancellationToken,
        string? identityBaseUrl = null,
        string? partiesBaseUrl = null)
    {
        var result = await authApiClient.LoginAsync(request, allowedRoles, cancellationToken, identityBaseUrl, partiesBaseUrl);
        if (result.IsFailure)
        {
            return result;
        }

        var resolvedIdentityBaseUrl = string.IsNullOrWhiteSpace(identityBaseUrl)
            ? authApiClient.GetConfiguredIdentityBaseUrl()
            : identityBaseUrl;
        var resolvedPartiesBaseUrl = string.IsNullOrWhiteSpace(partiesBaseUrl)
            ? authApiClient.GetConfiguredPartiesBaseUrl()
            : partiesBaseUrl;

        sessionStore.SetSession(result.Value!, resolvedIdentityBaseUrl, resolvedPartiesBaseUrl);
        await authBootstrapService.PersistCurrentSessionAsync(cancellationToken);
        return result;
    }

    public async Task LogoutAsync(CancellationToken cancellationToken)
    {
        var refreshToken = sessionStore.Session?.RefreshToken;
        if (!string.IsNullOrWhiteSpace(refreshToken))
        {
            await authApiClient.LogoutAsync(refreshToken, cancellationToken, sessionStore.IdentityBaseUrl);
        }

        sessionStore.Clear();
        await authBootstrapService.ClearAsync(cancellationToken);
    }
}
