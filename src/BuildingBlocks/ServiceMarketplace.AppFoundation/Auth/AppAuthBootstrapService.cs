using Microsoft.Extensions.Logging;

namespace ServiceMarketplace.AppFoundation.Auth;

public sealed class AppAuthBootstrapService(
    AppAuthSessionStore sessionStore,
    AppAuthApiClient authApiClient,
    IAppAuthSessionPersistence sessionPersistence,
    IAppBiometricAuthService biometricAuthService,
    ILogger<AppAuthBootstrapService> logger)
{
    private PersistedAppAuthSession? pendingBiometricSession;
    private AppAuthBootstrapSnapshot? snapshot;

    public AppAuthBootstrapSnapshot CurrentSnapshot
        => snapshot ?? new AppAuthBootstrapSnapshot(AppAuthViewState.Bootstrapping, false, Message: "Preparing your workspace...");

    public async Task<AppAuthBootstrapSnapshot> EnsureResolvedAsync(
        IReadOnlyCollection<string> allowedRoles,
        bool preferBiometric,
        CancellationToken cancellationToken)
    {
        if (snapshot is not null)
        {
            return snapshot;
        }

        snapshot = new AppAuthBootstrapSnapshot(AppAuthViewState.Bootstrapping, false, Message: "Preparing your workspace...");

        var persisted = await sessionPersistence.TryLoadAsync(cancellationToken);
        if (persisted is null)
        {
            snapshot = new AppAuthBootstrapSnapshot(AppAuthViewState.Anonymous, false);
            return snapshot;
        }

        sessionStore.RememberEndpoints(persisted.IdentityBaseUrl, persisted.PartiesBaseUrl);

        if (preferBiometric && await biometricAuthService.CanUseBiometricAsync(cancellationToken))
        {
            pendingBiometricSession = persisted;
            snapshot = new AppAuthBootstrapSnapshot(
                AppAuthViewState.Anonymous,
                true,
                persisted.Session.User.DisplayName,
                persisted.Session.User.Email);

            return snapshot;
        }

        snapshot = await TryRestoreAsync(persisted, allowedRoles, cancellationToken);
        return snapshot;
    }

    public async Task<AppAuthBootstrapSnapshot> ResumeWithBiometricAsync(
        IReadOnlyCollection<string> allowedRoles,
        CancellationToken cancellationToken)
    {
        if (pendingBiometricSession is null)
        {
            return snapshot ?? new AppAuthBootstrapSnapshot(AppAuthViewState.Anonymous, false);
        }

        var biometricResult = await biometricAuthService.TryAuthenticateAsync("Unlock your workspace", cancellationToken);
        if (!biometricResult.IsSuccess)
        {
            return snapshot = new AppAuthBootstrapSnapshot(
                AppAuthViewState.Anonymous,
                true,
                pendingBiometricSession.Session.User.DisplayName,
                pendingBiometricSession.Session.User.Email,
                biometricResult.ErrorMessage ?? "Biometric sign-in was not completed.");
        }

        snapshot = await TryRestoreAsync(pendingBiometricSession, allowedRoles, cancellationToken);
        return snapshot;
    }

    public async Task PersistCurrentSessionAsync(CancellationToken cancellationToken)
    {
        if (sessionStore.Session is null)
        {
            return;
        }

        await sessionPersistence.SaveAsync(
            new PersistedAppAuthSession(
                sessionStore.Session,
                sessionStore.IdentityBaseUrl,
                sessionStore.PartiesBaseUrl,
                DateTime.UtcNow),
            cancellationToken);

        snapshot = new AppAuthBootstrapSnapshot(
            AppAuthViewState.Authenticated,
            await biometricAuthService.CanUseBiometricAsync(cancellationToken),
            sessionStore.Session.User.DisplayName,
            sessionStore.Session.User.Email);
    }

    public async Task ClearAsync(CancellationToken cancellationToken)
    {
        pendingBiometricSession = null;
        snapshot = new AppAuthBootstrapSnapshot(AppAuthViewState.Anonymous, false);
        await sessionPersistence.ClearAsync(cancellationToken);
    }

    public void Reset() => snapshot = null;

    private async Task<AppAuthBootstrapSnapshot> TryRestoreAsync(
        PersistedAppAuthSession persisted,
        IReadOnlyCollection<string> allowedRoles,
        CancellationToken cancellationToken)
    {
        if (persisted.Session.AccessTokenExpiresUtc <= DateTime.UtcNow.AddSeconds(30))
        {
            await ClearAsync(cancellationToken);
            return new AppAuthBootstrapSnapshot(AppAuthViewState.Anonymous, false, Message: "Your session expired. Sign in again.");
        }

        var profileResult = await authApiClient.GetCurrentProfileAsync(
            persisted.Session.AccessToken,
            cancellationToken,
            persisted.PartiesBaseUrl);

        if (profileResult.IsFailure)
        {
            logger.LogInformation("Clearing persisted app session because profile resolution failed: {Code}", profileResult.Error?.Code);
            await ClearAsync(cancellationToken);
            return new AppAuthBootstrapSnapshot(AppAuthViewState.Anonymous, false, Message: "Sign in to continue.");
        }

        if (!AppAuthRouting.UserHasAnyRole(AppAuthApiClient.BuildClaimsPrincipal(profileResult.Value!.Roles), allowedRoles))
        {
            logger.LogInformation("Persisted app session is valid but does not match the requested surface.");
            sessionStore.Clear();
            await sessionPersistence.ClearAsync(cancellationToken);
            return new AppAuthBootstrapSnapshot(AppAuthViewState.AccessDenied, false, Message: "This account does not have access to this workspace.");
        }

        var refreshedSession = persisted.Session with
        {
            User = new AppAuthenticatedUser(
                profileResult.Value.UserId,
                profileResult.Value.Email,
                profileResult.Value.DisplayName,
                profileResult.Value.Roles,
                profileResult.Value.Permissions,
                profileResult.Value.EmailVerified,
                profileResult.Value.CustomerProfileId,
                profileResult.Value.ProviderProfileId,
                profileResult.Value.PublicSlug,
                profileResult.Value.PublicDisplayName,
                profileResult.Value.IsProviderVisible)
        };

        sessionStore.SetSession(refreshedSession, persisted.IdentityBaseUrl, persisted.PartiesBaseUrl);

        pendingBiometricSession = null;
        return new AppAuthBootstrapSnapshot(
            AppAuthViewState.Authenticated,
            await biometricAuthService.CanUseBiometricAsync(cancellationToken),
            refreshedSession.User.DisplayName,
            refreshedSession.User.Email);
    }
}
