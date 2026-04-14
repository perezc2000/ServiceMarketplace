using ServiceMarketplace.Contracts.Booking;
using ServiceMarketplace.Marketplace.Application.Abstractions;
using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.Marketplace.Application.UseCases;

public sealed record GetInstantBookingOfferingSnapshotQuery(string OfferingId);

public sealed class GetInstantBookingOfferingSnapshotHandler(IServiceOfferingSearchRepository searchRepository)
{
    public async Task<Result<InstantBookingOfferingSnapshotResponse>> HandleAsync(GetInstantBookingOfferingSnapshotQuery query, CancellationToken cancellationToken)
    {
        var offering = await searchRepository.GetByOfferingIdAsync(query.OfferingId, cancellationToken);
        if (offering is null || !offering.Searchable || !offering.InstantBookEligible)
        {
            return Result<InstantBookingOfferingSnapshotResponse>.Failure(new Error("marketplace.booking.offering_unavailable", "The selected offering is not currently available for instant booking."));
        }

        var amount = offering.BasePrice ?? offering.PriceFloor ?? offering.MinPrice;
        if (!amount.HasValue || amount.Value <= 0m)
        {
            return Result<InstantBookingOfferingSnapshotResponse>.Failure(new Error("marketplace.booking.instant_price_missing", "Instant booking requires a concrete price snapshot."));
        }

        return Result<InstantBookingOfferingSnapshotResponse>.Success(new InstantBookingOfferingSnapshotResponse(
            offering.OfferingId,
            offering.ProviderId,
            offering.ProviderUserId,
            offering.ProviderPublicSlug,
            offering.ProviderDisplayName,
            offering.CategoryId,
            offering.Title,
            offering.PricingModel,
            amount.Value,
            offering.Currency,
            offering.InstantBookEligible,
            offering.CoverageZoneCodes,
            offering.AvailableDayOfWeeks));
    }
}
