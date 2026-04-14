using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using ServiceMarketplace.Contracts.Reputation;
using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.Marketplace.Api.Composition;

public sealed class ReputationMarketplaceAccessOptions
{
    public string BaseUrl { get; set; } = "http://localhost:5240";
}

public sealed class ReputationMarketplaceClient(HttpClient httpClient, IOptions<ReputationMarketplaceAccessOptions> options)
{
    public async Task<Result<IReadOnlyDictionary<string, ProviderReputationSummaryResponse>>> QueryProviderSummariesAsync(IReadOnlyCollection<string> providerIds, CancellationToken cancellationToken)
    {
        var normalizedProviderIds = providerIds
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Select(id => id.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (normalizedProviderIds.Length == 0)
        {
            return Result<IReadOnlyDictionary<string, ProviderReputationSummaryResponse>>.Success(new Dictionary<string, ProviderReputationSummaryResponse>(StringComparer.OrdinalIgnoreCase));
        }

        using var response = await httpClient.PostAsJsonAsync(
            $"{Normalize(options.Value.BaseUrl)}/api/reputation/providers/summaries/query",
            new QueryProviderReputationSummariesRequest(normalizedProviderIds),
            SerializerOptions,
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            return Result<IReadOnlyDictionary<string, ProviderReputationSummaryResponse>>.Failure(await TryReadErrorAsync(response, cancellationToken));
        }

        var payload = await response.Content.ReadFromJsonAsync<IReadOnlyList<ProviderReputationSummaryResponse>>(SerializerOptions, cancellationToken);
        if (payload is null)
        {
            return Result<IReadOnlyDictionary<string, ProviderReputationSummaryResponse>>.Failure(new Error("marketplace.reputation.invalid_response", "The provider reputation summary response could not be parsed."));
        }

        return Result<IReadOnlyDictionary<string, ProviderReputationSummaryResponse>>.Success(
            payload.ToDictionary(item => item.ProviderId, StringComparer.OrdinalIgnoreCase));
    }

    public async Task<Result<FilteredProviderSetResponse>> FilterProvidersByMinimumRatingAsync(IReadOnlyCollection<string> providerIds, decimal minimumRating, CancellationToken cancellationToken)
    {
        var normalizedProviderIds = providerIds
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Select(id => id.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (normalizedProviderIds.Length == 0)
        {
            return Result<FilteredProviderSetResponse>.Success(new FilteredProviderSetResponse([], 0));
        }

        using var response = await httpClient.PostAsJsonAsync(
            $"{Normalize(options.Value.BaseUrl)}/api/reputation/providers/filter-by-rating",
            new FilterProvidersByMinimumRatingRequest(normalizedProviderIds, minimumRating),
            SerializerOptions,
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            return Result<FilteredProviderSetResponse>.Failure(await TryReadErrorAsync(response, cancellationToken));
        }

        var payload = await response.Content.ReadFromJsonAsync<FilteredProviderSetResponse>(SerializerOptions, cancellationToken);
        return payload is null
            ? Result<FilteredProviderSetResponse>.Failure(new Error("marketplace.reputation.invalid_response", "The provider rating filter response could not be parsed."))
            : Result<FilteredProviderSetResponse>.Success(payload);
    }

    public async Task<Result<IReadOnlyList<ProviderPublicReviewResponse>>> ListProviderPublicReviewsAsync(string providerId, int take, CancellationToken cancellationToken)
    {
        using var response = await httpClient.GetAsync(
            $"{Normalize(options.Value.BaseUrl)}/api/reputation/providers/{Uri.EscapeDataString(providerId)}/reviews?take={Math.Clamp(take, 1, 10)}",
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            return Result<IReadOnlyList<ProviderPublicReviewResponse>>.Failure(await TryReadErrorAsync(response, cancellationToken));
        }

        var payload = await response.Content.ReadFromJsonAsync<IReadOnlyList<ProviderPublicReviewResponse>>(SerializerOptions, cancellationToken);
        return payload is null
            ? Result<IReadOnlyList<ProviderPublicReviewResponse>>.Failure(new Error("marketplace.reputation.invalid_response", "The provider review response could not be parsed."))
            : Result<IReadOnlyList<ProviderPublicReviewResponse>>.Success(payload);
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
