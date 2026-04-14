using Microsoft.Extensions.Options;
using ServiceMarketplace.Contracts.Reputation;
using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.Reputation.Api.Composition;

public sealed class BookingReviewAccessOptions
{
    public string BaseUrl { get; set; } = "http://localhost:5230";
}

public sealed class BookingReviewEligibilityClient(HttpClient httpClient, IOptions<BookingReviewAccessOptions> options)
{
    public async Task<Result<CustomerBookingReviewContextResponse>> GetCustomerReviewContextAsync(string bookingId, string authorizationHeader, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(authorizationHeader))
        {
            return Result<CustomerBookingReviewContextResponse>.Failure(new Error("reputation.review.unauthorized", "An authenticated customer session is required."));
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, $"{Normalize(options.Value.BaseUrl)}/api/booking/me/customer-bookings/{bookingId}/review-context");
        request.Headers.TryAddWithoutValidation("Authorization", authorizationHeader);

        var response = await httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return Result<CustomerBookingReviewContextResponse>.Failure(await TryReadErrorAsync(response, cancellationToken));
        }

        var payload = await response.Content.ReadFromJsonAsync<CustomerBookingReviewContextResponse>(cancellationToken: cancellationToken);
        return payload is null
            ? Result<CustomerBookingReviewContextResponse>.Failure(new Error("reputation.review.invalid_response", "The booking review context could not be loaded."))
            : Result<CustomerBookingReviewContextResponse>.Success(payload);
    }

    private static string Normalize(string baseUrl) => baseUrl.TrimEnd('/');

    private static async Task<Error> TryReadErrorAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var payload = await response.Content.ReadFromJsonAsync<ProblemDetailsEnvelope>(cancellationToken: cancellationToken);
        return payload?.Error is null
            ? new Error("reputation.review.remote_failure", $"The booking review context request failed with status {(int)response.StatusCode}.")
            : new Error(payload.Error.Code, payload.Error.Message);
    }

    private sealed class ProblemDetailsEnvelope
    {
        public ErrorEnvelope? Error { get; set; }
    }

    private sealed class ErrorEnvelope
    {
        public string Code { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
    }
}
