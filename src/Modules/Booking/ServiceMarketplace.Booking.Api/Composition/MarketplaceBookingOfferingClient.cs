using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using ServiceMarketplace.Booking.Application.Abstractions;
using ServiceMarketplace.Contracts.Booking;
using ServiceMarketplace.SharedKernel.Primitives;
using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.Booking.Api.Composition;

public sealed class MarketplaceBookingAccessOptions
{
    public string BaseUrl { get; set; } = "http://localhost:5198";
}

public sealed class MarketplaceBookingOfferingClient(HttpClient httpClient, IOptions<MarketplaceBookingAccessOptions> options)
{
    public async Task<Result<InstantBookingOfferingSnapshot>> GetInstantBookingOfferingSnapshotAsync(string offeringId, string authorizationHeader, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(authorizationHeader))
        {
            return Result<InstantBookingOfferingSnapshot>.Failure(new Error("booking.marketplace.unauthorized", "An authenticated customer session is required."));
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, $"{Normalize(options.Value.BaseUrl)}/api/marketplace/me/instant-booking-offerings/{offeringId}");
        request.Headers.TryAddWithoutValidation("Authorization", authorizationHeader);
        using var response = await httpClient.SendAsync(request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            return Result<InstantBookingOfferingSnapshot>.Failure(await TryReadErrorAsync(response, cancellationToken));
        }

        var payload = await response.Content.ReadFromJsonAsync<InstantBookingOfferingSnapshotResponse>(SerializerOptions, cancellationToken);
        if (payload is null)
        {
            return Result<InstantBookingOfferingSnapshot>.Failure(new Error("booking.marketplace.invalid_response", "The instant-booking offering snapshot could not be loaded."));
        }

        return Result<InstantBookingOfferingSnapshot>.Success(new InstantBookingOfferingSnapshot(
            payload.OfferingId,
            payload.ProviderId,
            payload.ProviderUserId,
            payload.ProviderPublicSlug,
            payload.ProviderDisplayName,
            payload.CategoryId,
            payload.Title,
            payload.PricingModel,
            payload.PriceAmount,
            payload.Currency,
            payload.InstantBookEligible,
            payload.CoverageZoneCodes,
            payload.AvailableDayOfWeeks));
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
