using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using ServiceMarketplace.Contracts.Parties;
using ServiceMarketplace.Marketplace.Application.Abstractions;
using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.Marketplace.Api.Composition;

public sealed class PartiesMarketplaceAccessOptions
{
    public string BaseUrl { get; set; } = "http://localhost:5013";
}

public sealed class PartiesMarketplaceProjectionClient(HttpClient httpClient, IOptions<PartiesMarketplaceAccessOptions> options)
{
    public async Task<Result<CurrentUserProfileResponse>> GetCurrentUserProfileAsync(string authorizationHeader, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(authorizationHeader))
        {
            return Result<CurrentUserProfileResponse>.Failure(new Error("marketplace.party_projection.unauthorized", "An authenticated session is required."));
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, $"{Normalize(options.Value.BaseUrl)}/api/parties/me");
        request.Headers.TryAddWithoutValidation("Authorization", authorizationHeader);
        using var response = await httpClient.SendAsync(request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            return Result<CurrentUserProfileResponse>.Failure(await TryReadErrorAsync(response, cancellationToken));
        }

        var payload = await response.Content.ReadFromJsonAsync<CurrentUserProfileResponse>(SerializerOptions, cancellationToken);
        return payload is null
            ? Result<CurrentUserProfileResponse>.Failure(new Error("marketplace.party_projection.invalid_response", "The current party projection could not be loaded."))
            : Result<CurrentUserProfileResponse>.Success(payload);
    }

    public async Task<Result<ProviderDiscoveryProjection>> GetCurrentProviderProjectionAsync(string authorizationHeader, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(authorizationHeader))
        {
            return Result<ProviderDiscoveryProjection>.Failure(new Error("marketplace.provider_projection.unauthorized", "An authenticated provider session is required."));
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, $"{Normalize(options.Value.BaseUrl)}/api/parties/me/provider-onboarding");
        request.Headers.TryAddWithoutValidation("Authorization", authorizationHeader);
        using var response = await httpClient.SendAsync(request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            return Result<ProviderDiscoveryProjection>.Failure(await TryReadErrorAsync(response, cancellationToken));
        }

        var payload = await response.Content.ReadFromJsonAsync<ProviderOnboardingResponse>(SerializerOptions, cancellationToken);
        if (payload is null)
        {
            return Result<ProviderDiscoveryProjection>.Failure(new Error("marketplace.provider_projection.invalid_response", "The provider discovery projection could not be loaded."));
        }

        return Result<ProviderDiscoveryProjection>.Success(new ProviderDiscoveryProjection(
            payload.ProviderProfileId,
            payload.UserId,
            payload.PublicSlug,
            payload.PublicDisplayName,
            payload.LegalBusinessName,
            payload.ServiceCategoryCodes,
            payload.CoverageZones.Select(zone => new ProviderCoverageSnapshot(zone.ZoneCode, zone.DisplayName)).ToArray(),
            payload.WeeklyWindows.Select(window => (int)window.DayOfWeek).Distinct().ToArray(),
            payload.TrustBadges,
            payload.CustomerVisibleTrustSummary,
            string.Equals(payload.VerificationStatus, "Approved", StringComparison.OrdinalIgnoreCase),
            payload.IsProviderVisible));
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

    private static string Normalize(string baseUrl) => baseUrl.Trim().TrimEnd('/');

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private sealed record ApiErrorEnvelope(ApiErrorBody? Error);
    private sealed record ApiErrorBody(string Code, string Message);
}
