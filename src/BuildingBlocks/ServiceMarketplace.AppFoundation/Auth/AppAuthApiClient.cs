using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Extensions.Options;
using ServiceMarketplace.AppFoundation.Configuration;
using ServiceMarketplace.Contracts.Identity;
using ServiceMarketplace.Contracts.Parties;
using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.AppFoundation.Auth;

public sealed class AppAuthApiClient(HttpClient httpClient, IOptions<ApiEndpointsOptions> endpointOptions)
{
    public async Task<Result<AppAuthSession>> LoginAsync(
        LoginRequest request,
        IReadOnlyCollection<string> allowedRoles,
        CancellationToken cancellationToken,
        string? identityBaseUrl = null,
        string? partiesBaseUrl = null)
    {
        var accessResult = await PostAsync<LoginRequest, AccessSessionResponse>(
            ResolveIdentityBaseUrl(identityBaseUrl),
            "/api/identity/login",
            request,
            cancellationToken);

        if (accessResult.IsFailure)
        {
            return Result<AppAuthSession>.Failure(accessResult.Error!);
        }

        var profileResult = await GetCurrentProfileAsync(accessResult.Value!.AccessToken, cancellationToken, partiesBaseUrl);
        if (profileResult.IsFailure)
        {
            return Result<AppAuthSession>.Failure(profileResult.Error!);
        }

        if (!profileResult.Value!.Roles.Any(role => allowedRoles.Contains(role, StringComparer.OrdinalIgnoreCase)))
        {
            return Result<AppAuthSession>.Failure(new Error("app.auth.insufficient_role", "This account does not have access to the requested application surface."));
        }

        return Result<AppAuthSession>.Success(BuildSession(profileResult.Value, accessResult.Value));
    }

    public Task<Result<PartyProfileResponse>> RegisterCustomerAsync(RegisterCustomerRequest request, CancellationToken cancellationToken, string? partiesBaseUrl = null)
        => PostAsync<RegisterCustomerRequest, PartyProfileResponse>(
            ResolvePartiesBaseUrl(partiesBaseUrl),
            "/api/parties/register/customer",
            request,
            cancellationToken);

    public Task<Result<PartyProfileResponse>> RegisterProviderAsync(RegisterProviderRequest request, CancellationToken cancellationToken, string? partiesBaseUrl = null)
        => PostAsync<RegisterProviderRequest, PartyProfileResponse>(
            ResolvePartiesBaseUrl(partiesBaseUrl),
            "/api/parties/register/provider",
            request,
            cancellationToken);

    public Task<Result<PartyProfileResponse>> BootstrapAdminAsync(BootstrapAdminRequest request, CancellationToken cancellationToken, string? partiesBaseUrl = null)
        => PostAsync<BootstrapAdminRequest, PartyProfileResponse>(
            ResolvePartiesBaseUrl(partiesBaseUrl),
            "/api/parties/bootstrap/admin",
            request,
            cancellationToken);

    public async Task<Result> LogoutAsync(string refreshToken, CancellationToken cancellationToken, string? identityBaseUrl = null)
    {
        var result = await PostAsync<LogoutRequest, EmptyApiResponse>(
            ResolveIdentityBaseUrl(identityBaseUrl),
            "/api/identity/logout",
            new LogoutRequest(refreshToken),
            cancellationToken,
            treatNoContentAsSuccess: true);

        return result.IsFailure ? Result.Failure(result.Error!) : Result.Success();
    }

    public async Task<Result<CurrentUserProfileResponse>> GetCurrentProfileAsync(string accessToken, CancellationToken cancellationToken, string? partiesBaseUrl = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, Combine(ResolvePartiesBaseUrl(partiesBaseUrl), "/api/parties/me"));
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        return await ReadResponseAsync<CurrentUserProfileResponse>(response, cancellationToken);
    }

    public async Task<Result<CurrentUserProfileResponse>> UpdateCustomerProfileAsync(string accessToken, UpdateCustomerProfileRequest request, CancellationToken cancellationToken, string? partiesBaseUrl = null)
        => await SendAuthorizedAsync<UpdateCustomerProfileRequest, CurrentUserProfileResponse>(
            HttpMethod.Put,
            "/api/parties/me/customer-profile",
            accessToken,
            request,
            ResolvePartiesBaseUrl(partiesBaseUrl),
            cancellationToken);

    public async Task<Result<CurrentUserProfileResponse>> UpdateProviderProfileAsync(string accessToken, UpdateProviderProfileRequest request, CancellationToken cancellationToken, string? partiesBaseUrl = null)
        => await SendAuthorizedAsync<UpdateProviderProfileRequest, CurrentUserProfileResponse>(
            HttpMethod.Put,
            "/api/parties/me/provider-profile",
            accessToken,
            request,
            ResolvePartiesBaseUrl(partiesBaseUrl),
            cancellationToken);

    public async Task<Result<ProviderOnboardingResponse>> GetCurrentProviderOnboardingAsync(string accessToken, CancellationToken cancellationToken, string? partiesBaseUrl = null)
        => await SendAuthorizedAsync<object?, ProviderOnboardingResponse>(
            HttpMethod.Get,
            "/api/parties/me/provider-onboarding",
            accessToken,
            null,
            ResolvePartiesBaseUrl(partiesBaseUrl),
            cancellationToken);

    public async Task<Result<ProviderOnboardingResponse>> UpdateProviderOnboardingAsync(string accessToken, UpdateProviderProfileRequest request, CancellationToken cancellationToken, string? partiesBaseUrl = null)
        => await SendAuthorizedAsync<UpdateProviderProfileRequest, ProviderOnboardingResponse>(
            HttpMethod.Put,
            "/api/parties/me/provider-onboarding",
            accessToken,
            request,
            ResolvePartiesBaseUrl(partiesBaseUrl),
            cancellationToken);

    public async Task<Result<ProviderDocumentResponse>> UploadProviderDocumentAsync(string accessToken, UploadProviderDocumentRequest request, CancellationToken cancellationToken, string? partiesBaseUrl = null)
        => await SendAuthorizedAsync<UploadProviderDocumentRequest, ProviderDocumentResponse>(
            HttpMethod.Post,
            "/api/parties/me/provider-onboarding/documents",
            accessToken,
            request,
            ResolvePartiesBaseUrl(partiesBaseUrl),
            cancellationToken);

    public async Task<Result<ProviderOnboardingResponse>> SubmitProviderForReviewAsync(string accessToken, SubmitProviderOnboardingRequest request, CancellationToken cancellationToken, string? partiesBaseUrl = null)
        => await SendAuthorizedAsync<SubmitProviderOnboardingRequest, ProviderOnboardingResponse>(
            HttpMethod.Post,
            "/api/parties/me/provider-onboarding/submit",
            accessToken,
            request,
            ResolvePartiesBaseUrl(partiesBaseUrl),
            cancellationToken);

    public async Task<Result<IReadOnlyList<ProviderReviewQueueItemResponse>>> ListProviderReviewQueueAsync(string accessToken, CancellationToken cancellationToken, string? partiesBaseUrl = null)
        => await SendAuthorizedAsync<object?, IReadOnlyList<ProviderReviewQueueItemResponse>>(
            HttpMethod.Get,
            "/api/parties/admin/provider-reviews",
            accessToken,
            null,
            ResolvePartiesBaseUrl(partiesBaseUrl),
            cancellationToken);

    public async Task<Result<ProviderReviewSubmissionResponse>> GetProviderReviewSubmissionAsync(string accessToken, string providerProfileId, CancellationToken cancellationToken, string? partiesBaseUrl = null)
        => await SendAuthorizedAsync<object?, ProviderReviewSubmissionResponse>(
            HttpMethod.Get,
            $"/api/parties/admin/provider-reviews/{providerProfileId}",
            accessToken,
            null,
            ResolvePartiesBaseUrl(partiesBaseUrl),
            cancellationToken);

    public async Task<Result<ProviderReviewSubmissionResponse>> ReviewProviderAsync(string accessToken, string providerProfileId, ReviewProviderVerificationRequest request, CancellationToken cancellationToken, string? partiesBaseUrl = null)
        => await SendAuthorizedAsync<ReviewProviderVerificationRequest, ProviderReviewSubmissionResponse>(
            HttpMethod.Post,
            $"/api/parties/admin/provider-reviews/{providerProfileId}",
            accessToken,
            request,
            ResolvePartiesBaseUrl(partiesBaseUrl),
            cancellationToken);

    public Task<Result<ProviderPublicProfileResponse>> GetProviderPublicProfileAsync(string publicSlug, CancellationToken cancellationToken, string? partiesBaseUrl = null)
        => GetAsync<ProviderPublicProfileResponse>(
            ResolvePartiesBaseUrl(partiesBaseUrl),
            $"/api/parties/providers/{publicSlug}",
            cancellationToken);

    public string GetConfiguredIdentityBaseUrl() => ResolveIdentityBaseUrl(null);
    public string GetConfiguredPartiesBaseUrl() => ResolvePartiesBaseUrl(null);

    public static string CreateIdempotencyKey(string prefix)
    {
        var randomBytes = RandomNumberGenerator.GetBytes(12);
        return $"{prefix}-{Convert.ToHexString(randomBytes).ToLowerInvariant()}";
    }

    private async Task<Result<TResponse>> SendAuthorizedAsync<TRequest, TResponse>(HttpMethod method, string path, string accessToken, TRequest? payload, string baseUrl, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, Combine(baseUrl, path));
        if (payload is not null)
        {
            request.Content = JsonContent.Create(payload, options: SerializerOptions);
        }

        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        return await ReadResponseAsync<TResponse>(response, cancellationToken);
    }

    private async Task<Result<TResponse>> GetAsync<TResponse>(string baseUrl, string path, CancellationToken cancellationToken)
    {
        using var response = await httpClient.GetAsync(Combine(baseUrl, path), cancellationToken);
        return await ReadResponseAsync<TResponse>(response, cancellationToken);
    }

    private async Task<Result<TResponse>> PostAsync<TRequest, TResponse>(string baseUrl, string path, TRequest payload, CancellationToken cancellationToken, bool treatNoContentAsSuccess = false)
    {
        using var response = await httpClient.PostAsJsonAsync(Combine(baseUrl, path), payload, SerializerOptions, cancellationToken);
        return await ReadResponseAsync<TResponse>(response, cancellationToken, treatNoContentAsSuccess);
    }

    private async Task<Result<TResponse>> ReadResponseAsync<TResponse>(HttpResponseMessage response, CancellationToken cancellationToken, bool treatNoContentAsSuccess = false)
    {
        if (response.IsSuccessStatusCode)
        {
            if (treatNoContentAsSuccess && response.StatusCode == System.Net.HttpStatusCode.NoContent)
            {
                return Result<TResponse>.Success((TResponse)(object)new EmptyApiResponse());
            }

            var payload = await response.Content.ReadFromJsonAsync<TResponse>(SerializerOptions, cancellationToken);
            if (payload is null)
            {
                return Result<TResponse>.Failure(new Error("app.auth.invalid_response", "The service returned an unexpected response."));
            }

            return Result<TResponse>.Success(payload);
        }

        var error = await TryReadErrorAsync(response, cancellationToken);
        return Result<TResponse>.Failure(error);
    }

    private static async Task<Error> TryReadErrorAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            var payload = await response.Content.ReadFromJsonAsync<ApiErrorEnvelope>(SerializerOptions, cancellationToken);
            if (payload?.Error is not null)
            {
                return new Error(payload.Error.Code, payload.Error.Message);
            }
        }
        catch
        {
        }

        return new Error($"http.{(int)response.StatusCode}", $"The request failed with status {(int)response.StatusCode}.");
    }

    private static AppAuthSession BuildSession(CurrentUserProfileResponse profile, AccessSessionResponse access)
        => new(
            new AppAuthenticatedUser(
                profile.UserId,
                profile.Email,
                profile.DisplayName,
                access.User.Roles,
                access.User.Permissions,
                access.User.EmailVerified,
                profile.CustomerProfileId,
                profile.ProviderProfileId,
                profile.PublicSlug,
                profile.PublicDisplayName,
                profile.IsProviderVisible),
            access.AccessToken,
            access.RefreshToken,
            access.AccessTokenExpiresUtc,
            access.RefreshTokenExpiresUtc);

    private string ResolveIdentityBaseUrl(string? overrideBaseUrl)
        => string.IsNullOrWhiteSpace(overrideBaseUrl) ? Normalize(endpointOptions.Value.IdentityBaseUrl) : Normalize(overrideBaseUrl);

    private string ResolvePartiesBaseUrl(string? overrideBaseUrl)
        => string.IsNullOrWhiteSpace(overrideBaseUrl) ? Normalize(endpointOptions.Value.PartiesBaseUrl) : Normalize(overrideBaseUrl);

    private static string Normalize(string value) => value.Trim().TrimEnd('/');
    private static string Combine(string baseUrl, string path) => $"{Normalize(baseUrl)}{path}";

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private sealed record ApiErrorEnvelope(ApiErrorBody? Error);
    private sealed record ApiErrorBody(string Code, string Message);
    private sealed record EmptyApiResponse;
}