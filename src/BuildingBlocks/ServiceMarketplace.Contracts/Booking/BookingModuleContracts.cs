using ServiceMarketplace.Contracts.Marketplace;
using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.Contracts.Booking;

public sealed record AcceptedQuoteBookingHandoff(
    string BookingId,
    string QuoteId,
    string QuoteRequestId,
    string? OfferingId,
    string CategoryId,
    string ServiceTitle,
    string CustomerId,
    string CustomerUserId,
    string ProviderId,
    string ProviderUserId,
    string ProviderPublicSlug,
    string ProviderDisplayName,
    string CoverageZoneCode,
    DateTime ScheduledStartsAtUtc,
    DateTime ScheduledEndsAtUtc,
    decimal PriceAmount,
    string Currency,
    string PricingModel,
    bool VisitRequired,
    string? CustomerNotes,
    string? ProviderNotes,
    string? IdempotencyKey,
    DateTime AcceptedUtc);

public sealed record InstantBookingOfferingSnapshotResponse(
    string OfferingId,
    string ProviderId,
    string ProviderUserId,
    string ProviderPublicSlug,
    string ProviderDisplayName,
    string CategoryId,
    string Title,
    string PricingModel,
    decimal PriceAmount,
    string Currency,
    bool InstantBookEligible,
    string[] CoverageZoneCodes,
    int[] AvailableDayOfWeeks);

public interface IAcceptedQuoteBookingOrchestrator
{
    Task<Result<BookingSummaryResponse>> EnsureAcceptedQuoteBookingAsync(AcceptedQuoteBookingHandoff handoff, CancellationToken cancellationToken);
}

public interface IAcceptedQuoteBookingLookup
{
    Task<BookingSummaryResponse?> GetAcceptedQuoteBookingAsync(string quoteId, CancellationToken cancellationToken);
}
