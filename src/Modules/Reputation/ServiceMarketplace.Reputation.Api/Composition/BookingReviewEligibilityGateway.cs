using ServiceMarketplace.Reputation.Application.Abstractions;
using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.Reputation.Api.Composition;

public sealed class BookingReviewEligibilityGateway(BookingReviewEligibilityClient client) : IBookingReviewEligibilityGateway
{
    public async Task<Result<BookingReviewEligibility>> ValidateCustomerReviewEligibilityAsync(string bookingId, string accessToken, CancellationToken cancellationToken)
    {
        var result = await client.GetCustomerReviewContextAsync(bookingId, accessToken, cancellationToken);
        if (result.IsFailure)
        {
            return Result<BookingReviewEligibility>.Failure(result.Error!);
        }

        var context = result.Value!;
        return Result<BookingReviewEligibility>.Success(new BookingReviewEligibility(
            context.BookingId,
            context.ProviderId,
            context.CustomerId,
            context.CanSubmitReview));
    }
}
