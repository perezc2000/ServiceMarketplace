using ServiceMarketplace.SharedKernel.Primitives;
using BookingAggregate = ServiceMarketplace.Booking.Domain.Booking;
using ServiceMarketplace.Booking.Domain;

namespace ServiceMarketplace.Booking.Application.Abstractions;

public sealed record CustomerBookingActor(
    string UserId,
    string CustomerProfileId);

public sealed record ProviderCoverageSnapshot(
    string ZoneCode,
    string DisplayName);

public sealed record ProviderAvailabilityWindowSnapshot(
    DayOfWeek DayOfWeek,
    TimeOnly StartsAtLocalTime,
    TimeOnly EndsAtLocalTime);

public sealed record ProviderBookingProjection(
    string ProviderProfileId,
    string UserId,
    string PublicSlug,
    string PublicDisplayName,
    string BusinessName,
    IReadOnlyCollection<ProviderCoverageSnapshot> CoverageZones,
    bool IsProviderVisible,
    bool IsVerified);

public sealed record ProviderAvailabilitySnapshot(
    string ProviderId,
    string ProviderUserId,
    string PublicSlug,
    string PublicDisplayName,
    string BusinessName,
    bool IsProviderVisible,
    bool IsVerified,
    IReadOnlyCollection<ProviderCoverageSnapshot> CoverageZones,
    IReadOnlyCollection<ProviderAvailabilityWindowSnapshot> WeeklyWindows,
    IReadOnlyCollection<UtcDateTimeRange> BlockedPeriods);

public sealed record InstantBookingOfferingSnapshot(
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
    IReadOnlyCollection<string> CoverageZoneCodes,
    IReadOnlyCollection<int> AvailableDayOfWeeks);

public interface IBookingRepository
{
    Task<BookingAggregate?> GetByIdAsync(string bookingId, CancellationToken cancellationToken);
    Task<BookingAggregate?> GetByQuoteIdAsync(string quoteId, CancellationToken cancellationToken);
    Task<BookingAggregate?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken);
    Task<IReadOnlyList<BookingAggregate>> ListForCustomerAsync(string customerId, CancellationToken cancellationToken);
    Task<IReadOnlyList<BookingAggregate>> ListForProviderAsync(string providerId, CancellationToken cancellationToken);
    Task<IReadOnlyList<BookingAggregate>> ListAllAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<BookingAggregate>> ListProviderConflictsAsync(string providerId, UtcDateTimeRange scheduledWindow, string? excludeBookingId, CancellationToken cancellationToken);
    Task SaveAsync(BookingAggregate booking, CancellationToken cancellationToken);
}

public interface IBookingActionRepository
{
    Task<BookingActionRecord?> GetByBookingActionAndIdempotencyKeyAsync(string bookingId, string actionName, string idempotencyKey, CancellationToken cancellationToken);
    Task SaveAsync(BookingActionRecord actionRecord, CancellationToken cancellationToken);
}
