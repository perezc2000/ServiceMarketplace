using System.Text.Json;
using ServiceMarketplace.AppFoundation.Auth;

#if ANDROID
using AndroidX.Biometric;
using AndroidX.Core.Content;
using AndroidX.Fragment.App;
using Microsoft.Maui.ApplicationModel;
#endif

namespace ServiceMarketplace.Mobile.Professional.Auth;

public sealed class MobileAppAuthSessionPersistence : IAppAuthSessionPersistence
{
    private const string SessionStorageKey = "sm.mobile.professional.auth.session";

    public async Task<PersistedAppAuthSession?> TryLoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            var payload = await SecureStorage.Default.GetAsync(SessionStorageKey);
            return string.IsNullOrWhiteSpace(payload)
                ? null
                : JsonSerializer.Deserialize<PersistedAppAuthSession>(payload);
        }
        catch
        {
            return null;
        }
    }

    public Task SaveAsync(PersistedAppAuthSession session, CancellationToken cancellationToken)
        => SecureStorage.Default.SetAsync(SessionStorageKey, JsonSerializer.Serialize(session));

    public Task ClearAsync(CancellationToken cancellationToken)
    {
        SecureStorage.Default.Remove(SessionStorageKey);
        return Task.CompletedTask;
    }
}

public sealed class MobileBiometricAuthService : IAppBiometricAuthService
{
    public Task<bool> CanUseBiometricAsync(CancellationToken cancellationToken)
    {
#if ANDROID
        var manager = BiometricManager.From(Platform.AppContext);
        var result = manager.CanAuthenticate(BiometricManager.Authenticators.BiometricStrong | BiometricManager.Authenticators.DeviceCredential);
        return Task.FromResult(result == BiometricManager.BiometricSuccess);
#else
        return Task.FromResult(false);
#endif
    }

    public Task<AppBiometricResult> TryAuthenticateAsync(string reason, CancellationToken cancellationToken)
    {
#if ANDROID
        var activity = Platform.CurrentActivity as FragmentActivity;
        if (activity is null)
        {
            return Task.FromResult(AppBiometricResult.Failure("Biometric sign-in is not ready yet."));
        }

        var executor = ContextCompat.GetMainExecutor(activity);
        if (executor is null)
        {
            return Task.FromResult(AppBiometricResult.Failure("Biometric sign-in is not ready yet."));
        }

        var completion = new TaskCompletionSource<AppBiometricResult>();
        using var registration = cancellationToken.Register(() => completion.TrySetResult(AppBiometricResult.Failure("Biometric sign-in was cancelled.")));

        var prompt = new BiometricPrompt(activity, executor, new Callback(completion));
        var promptInfo = new BiometricPrompt.PromptInfo.Builder()
            .SetTitle("Service Marketplace")
            .SetSubtitle(reason)
            .SetAllowedAuthenticators(BiometricManager.Authenticators.BiometricStrong | BiometricManager.Authenticators.DeviceCredential)
            .Build();

        activity.RunOnUiThread(() => prompt.Authenticate(promptInfo));
        return completion.Task;
#else
        return Task.FromResult(AppBiometricResult.Failure("Biometric sign-in is not supported on this platform."));
#endif
    }

#if ANDROID
    private sealed class Callback(TaskCompletionSource<AppBiometricResult> completion) : BiometricPrompt.AuthenticationCallback
    {
        public override void OnAuthenticationSucceeded(BiometricPrompt.AuthenticationResult result)
            => completion.TrySetResult(AppBiometricResult.Success());

        public override void OnAuthenticationError(int errorCode, Java.Lang.ICharSequence? errString)
            => completion.TrySetResult(AppBiometricResult.Failure(errString?.ToString() ?? "Biometric sign-in could not be completed."));

        public override void OnAuthenticationFailed()
            => completion.TrySetResult(AppBiometricResult.Failure("Biometric sign-in was not recognized."));
    }
#endif
}
