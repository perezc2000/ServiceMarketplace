using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using ServiceMarketplace.Booking.Application.Abstractions;
using ServiceMarketplace.Contracts.Parties;
using ServiceMarketplace.SharedKernel.Primitives;
using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.Booking.Api.Composition;

public sealed class PartiesBookingAccessOptions
{
    public string BaseUrl { get; set; } = "http://localhost:5013";
}

public sealed class PartiesBookingProjectionClient(HttpClient httpClient, IOptions<PartiesBookingAccessOptions> options)
{
    public async Task<Result<CurrentUserProfileResponse>> GetCurrentUserProfileAsync(string authorizationHeader, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(authorizationHeader))
        {
            return Result<CurrentUserProfileResponse>.Failure(new Error("booking.party_projection.unauthorized", "An authenticated session is required."));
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
            ? Result<CurrentUserProfileResponse>.Failure(new Error("booking.party_projection.invalid_response", "The current party projection could not be loaded."))
            : Result<CurrentUserProfileResponse>.Success(payload);
    }

    public async Task<Result<ProviderBookingProjection>> GetCurrentProviderProjectionAsync(string authorizationHeader, CancellationToken cancellationToken)
    {
        var availability = await GetCurrentProviderAvailabilityAsync(authorizationHeader, cancellationToken);
        if (availability.IsFailure)
        {
            return Result<ProviderBookingProjection>.Failure(availability.Error!);
        }

        return Result<ProviderBookingProjection>.Success(new ProviderBookingProjection(
            availability.Value!.ProviderId,
            availability.Value.ProviderUserId,
            availability.Value.PublicSlug,
            availability.Value.PublicDisplayName,
            availability.Value.BusinessName,
            availability.Value.CoverageZones,
            availability.Value.IsProviderVisible,
            availability.Value.IsVerified));
    }

    public async Task<Result<ProviderAvailabilitySnapshot>> GetCurrentProviderAvailabilityAsync(string authorizationHeader, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(authorizationHeader))
        {
            return Result<ProviderAvailabilitySnapshot>.Failure(new Error("booking.provider_projection.unauthorized", "An authenticated provider session is required."));
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, $"{Normalize(options.Value.BaseUrl)}/api/parties/me/provider-onboarding");
        request.Headers.TryAddWithoutValidation("Authorization", authorizationHeader);
        using var response = await httpClient.SendAsync(request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            return Result<ProviderAvailabilitySnapshot>.Failure(await TryReadErrorAsync(response, cancellationToken));
        }

        var payload = await response.Content.ReadFromJsonAsync<ProviderOnboardingResponse>(SerializerOptions, cancellationToken);
        if (payload is null)
        {
            return Result<ProviderAvailabilitySnapshot>.Failure(new Error("booking.provider_projection.invalid_response", "The provider availability projection could not be loaded."));
        }

        return Result<ProviderAvailabilitySnapshot>.Success(new ProviderAvailabilitySnapshot(
            payload.ProviderProfileId,
            payload.UserId,
            payload.PublicSlug,
            payload.PublicDisplayName,
            payload.LegalBusinessName,
            payload.IsProviderVisible,
            string.Equals(payload.VerificationStatus, "Approved", StringComparison.OrdinalIgnoreCase),
            payload.CoverageZones.Select(zone => new ProviderCoverageSnapshot(zone.ZoneCode, zone.DisplayName)).ToArray(),
            payload.WeeklyWindows.Select(window => new ProviderAvailabilityWindowSnapshot(window.DayOfWeek, window.StartsAtLocalTime, window.EndsAtLocalTime)).ToArray(),
            payload.BlockedPeriods.Select(period => new UtcDateTimeRange(period.StartsAtUtc, period.EndsAtUtc)).ToArray()));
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
