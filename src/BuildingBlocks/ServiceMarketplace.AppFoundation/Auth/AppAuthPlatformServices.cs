namespace ServiceMarketplace.AppFoundation.Auth;

public interface IAppAuthSessionPersistence
{
    Task<PersistedAppAuthSession?> TryLoadAsync(CancellationToken cancellationToken);
    Task SaveAsync(PersistedAppAuthSession session, CancellationToken cancellationToken);
    Task ClearAsync(CancellationToken cancellationToken);
}

public interface IAppBiometricAuthService
{
    Task<bool> CanUseBiometricAsync(CancellationToken cancellationToken);
    Task<AppBiometricResult> TryAuthenticateAsync(string reason, CancellationToken cancellationToken);
}

public sealed record AppBiometricResult(bool IsSuccess, string? ErrorMessage = null)
{
    public static AppBiometricResult Success() => new(true);
    public static AppBiometricResult Failure(string? errorMessage) => new(false, errorMessage);
}

public sealed class NoOpAppAuthSessionPersistence : IAppAuthSessionPersistence
{
    public Task<PersistedAppAuthSession?> TryLoadAsync(CancellationToken cancellationToken) => Task.FromResult<PersistedAppAuthSession?>(null);
    public Task SaveAsync(PersistedAppAuthSession session, CancellationToken cancellationToken) => Task.CompletedTask;
    public Task ClearAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

public sealed class NoOpAppBiometricAuthService : IAppBiometricAuthService
{
    public Task<bool> CanUseBiometricAsync(CancellationToken cancellationToken) => Task.FromResult(false);

    public Task<AppBiometricResult> TryAuthenticateAsync(string reason, CancellationToken cancellationToken)
        => Task.FromResult(AppBiometricResult.Failure("Biometric sign-in is not available on this surface."));
}
