using Microsoft.Extensions.Logging.Abstractions;
using ServiceMarketplace.Booking.Application.Abstractions;
using ServiceMarketplace.Booking.Application.UseCases;
using ServiceMarketplace.Booking.Domain;
using ServiceMarketplace.Contracts.Marketplace;
using ServiceMarketplace.SharedKernel.Primitives;
using BookingAggregate = ServiceMarketplace.Booking.Domain.Booking;

namespace ServiceMarketplace.Api.Tests;

[TestClass]
public sealed class MarketplaceBookingApplicationTests
{
    [TestMethod]
    public async Task CreateInstantBookingHandler_ReplaysIdempotently()
    {
        var utcNow = Utc(2026, 4, 12, 9, 0, 0);
        var bookingRepository = new InMemoryBookingRepository();

        var handler = new CreateInstantBookingHandler(
            bookingRepository,
            new FrozenTimeProvider(utcNow),
            NullLogger<CreateInstantBookingHandler>.Instance);

        var command = new CreateInstantBookingCommand(
            new CustomerBookingActor("user-customer-1", "customer-1"),
            CreateInstantOfferingSnapshot(),
            new CreateInstantBookingRequest(
                "offering-1",
                "CCS-WEST",
                utcNow.AddDays(1),
                utcNow.AddDays(1).AddHours(2),
                new BookingAddressRequest("123 Main Street", null, "Caracas", "Distrito Capital", "1010", "VE", "Service"),
                "Please ring the front desk.",
                "instant-booking-key-1"));

        var first = await handler.HandleAsync(command, CancellationToken.None);
        var second = await handler.HandleAsync(command, CancellationToken.None);

        Assert.IsTrue(first.IsSuccess);
        Assert.IsTrue(second.IsSuccess);
        Assert.AreEqual(first.Value!.Id, second.Value!.Id);
        Assert.AreEqual(1, bookingRepository.Count);
        Assert.AreEqual("AwaitingProviderConfirmation", first.Value.Status);
    }

    [TestMethod]
    public async Task BookingHandlers_Run_Customer_And_Provider_Lifecycle_Flow()
    {
        var utcNow = Utc(2026, 4, 12, 9, 0, 0);
        var bookingRepository = new InMemoryBookingRepository();
        var actionRepository = new InMemoryBookingActionRepository();

        var booking = BookingAggregate.CreateFromAcceptedQuote(
            "booking-1",
            "quote-1",
            "request-1",
            null,
            "category-1",
            "Residential Cleaning",
            "customer-1",
            "user-customer-1",
            "provider-1",
            "user-provider-1",
            "provider-clean",
            "Provider Clean",
            "CCS-WEST",
            new UtcDateTimeRange(utcNow.AddDays(1), utcNow.AddDays(1).AddHours(2)),
            BookingPriceSnapshot.Create(new Money(95m, "USD"), "Fixed").Value!,
            false,
            "Customer note",
            "Provider quote note",
            "accept-key-1",
            utcNow).Value!;
        await bookingRepository.SaveAsync(booking, CancellationToken.None);

        var confirmHandler = new ConfirmCustomerBookingHandler(bookingRepository, actionRepository, new FrozenTimeProvider(utcNow.AddMinutes(5)));
        var providerAcceptHandler = new AcceptProviderBookingHandler(bookingRepository, actionRepository, new FrozenTimeProvider(utcNow.AddMinutes(10)));
        var startHandler = new StartProviderBookingHandler(bookingRepository, actionRepository, new FrozenTimeProvider(utcNow.AddDays(1)));
        var completeHandler = new CompleteProviderBookingHandler(bookingRepository, actionRepository, new FrozenTimeProvider(utcNow.AddDays(1).AddHours(2)));
        var reviewContextHandler = new GetCustomerBookingReviewContextHandler(bookingRepository);

        var confirmed = await confirmHandler.HandleAsync(
            new ConfirmCustomerBookingCommand(
                booking.Id,
                new CustomerBookingActor("user-customer-1", "customer-1"),
                new ConfirmCustomerBookingRequest(
                    new BookingAddressRequest("123 Main Street", null, "Caracas", "Distrito Capital", "1010", "VE", "Service"),
                    "Use the lobby entrance.",
                    "confirm-key-1")),
            CancellationToken.None);

        var accepted = await providerAcceptHandler.HandleAsync(
            new AcceptProviderBookingCommand(
                booking.Id,
                CreateProviderProjection(),
                new ProviderBookingDecisionRequest("Confirmed for the requested window.", "provider-accept-key-1")),
            CancellationToken.None);

        var started = await startHandler.HandleAsync(
            new StartProviderBookingCommand(booking.Id, CreateProviderProjection(), "provider-start-key-1"),
            CancellationToken.None);

        var completed = await completeHandler.HandleAsync(
            new CompleteProviderBookingCommand(
                booking.Id,
                CreateProviderProjection(),
                new CompleteBookingRequest("Job finished successfully.", ["evidence/photo-1"], "provider-complete-key-1")),
            CancellationToken.None);

        var reviewContext = await reviewContextHandler.HandleAsync(
            new GetCustomerBookingReviewContextQuery(
                booking.Id,
                new CustomerBookingActor("user-customer-1", "customer-1")),
            CancellationToken.None);

        Assert.IsTrue(confirmed.IsSuccess);
        Assert.IsTrue(accepted.IsSuccess);
        Assert.IsTrue(started.IsSuccess);
        Assert.IsTrue(completed.IsSuccess);
        Assert.IsTrue(reviewContext.IsSuccess);
        Assert.AreEqual("Completed", completed.Value!.Status);
        Assert.IsTrue(reviewContext.Value!.CanSubmitReview);
        Assert.AreEqual("provider-1", reviewContext.Value.ProviderId);
        Assert.AreEqual(4, actionRepository.Count);
    }

    [TestMethod]
    public async Task RequestProviderBookingRescheduleHandler_Rejects_Blocked_Or_Conflicting_Windows()
    {
        var utcNow = Utc(2026, 4, 12, 9, 0, 0);
        var bookingRepository = new InMemoryBookingRepository();
        var actionRepository = new InMemoryBookingActionRepository();

        var targetBooking = CreateConfirmedBooking("booking-1", utcNow.AddDays(1), utcNow.AddDays(1).AddHours(2));
        var conflictingBooking = CreateConfirmedBooking("booking-2", utcNow.AddDays(2), utcNow.AddDays(2).AddHours(2));
        await bookingRepository.SaveAsync(targetBooking, CancellationToken.None);
        await bookingRepository.SaveAsync(conflictingBooking, CancellationToken.None);

        var blockedAvailability = new ProviderAvailabilitySnapshot(
            "provider-1",
            "user-provider-1",
            "provider-clean",
            "Provider Clean",
            "Provider Clean LLC",
            true,
            true,
            [new ProviderCoverageSnapshot("CCS-WEST", "Caracas West")],
            [
                new ProviderAvailabilityWindowSnapshot(DayOfWeek.Tuesday, new TimeOnly(8, 0), new TimeOnly(18, 0)),
                new ProviderAvailabilityWindowSnapshot(DayOfWeek.Wednesday, new TimeOnly(8, 0), new TimeOnly(18, 0))
            ],
            [new UtcDateTimeRange(utcNow.AddDays(3), utcNow.AddDays(3).AddHours(2))]);

        var handler = new RequestProviderBookingRescheduleHandler(
            bookingRepository,
            actionRepository,
            new FrozenTimeProvider(utcNow.AddMinutes(15)));

        var blocked = await handler.HandleAsync(
            new RequestProviderBookingRescheduleCommand(
                targetBooking.Id,
                blockedAvailability,
                new RescheduleBookingRequest(utcNow.AddDays(3), utcNow.AddDays(3).AddHours(1), "Blocked time", "provider-reschedule-key-1")),
            CancellationToken.None);

        var conflicting = await handler.HandleAsync(
            new RequestProviderBookingRescheduleCommand(
                targetBooking.Id,
                blockedAvailability with { BlockedPeriods = [] },
                new RescheduleBookingRequest(utcNow.AddDays(2), utcNow.AddDays(2).AddHours(1), "Conflicts with another booking", "provider-reschedule-key-2")),
            CancellationToken.None);

        Assert.IsTrue(blocked.IsFailure);
        Assert.AreEqual("marketplace.booking.blocked_period_conflict", blocked.Error!.Code);
        Assert.IsTrue(conflicting.IsFailure);
        Assert.AreEqual("marketplace.booking.schedule_conflict", conflicting.Error!.Code);
    }

    [TestMethod]
    public async Task GetProviderBookingScheduleHandler_Returns_Availability_And_Scheduled_Bookings()
    {
        var utcNow = Utc(2026, 4, 12, 9, 0, 0);
        var bookingRepository = new InMemoryBookingRepository();
        await bookingRepository.SaveAsync(CreateConfirmedBooking("booking-1", utcNow.AddDays(1), utcNow.AddDays(1).AddHours(2)), CancellationToken.None);
        await bookingRepository.SaveAsync(CreateConfirmedBooking("booking-2", utcNow.AddDays(3), utcNow.AddDays(3).AddHours(2)), CancellationToken.None);

        var handler = new GetProviderBookingScheduleHandler(bookingRepository);
        var result = await handler.HandleAsync(
            new GetProviderBookingScheduleQuery(
                new ProviderAvailabilitySnapshot(
                    "provider-1",
                    "user-provider-1",
                    "provider-clean",
                    "Provider Clean",
                    "Provider Clean LLC",
                    true,
                    true,
                    [new ProviderCoverageSnapshot("CCS-WEST", "Caracas West")],
                    [
                        new ProviderAvailabilityWindowSnapshot(DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(18, 0)),
                        new ProviderAvailabilityWindowSnapshot(DayOfWeek.Wednesday, new TimeOnly(8, 0), new TimeOnly(18, 0))
                    ],
                    [new UtcDateTimeRange(utcNow.AddDays(5), utcNow.AddDays(5).AddHours(3))])),
            CancellationToken.None);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(2, result.Value!.WeeklyWindows.Length);
        Assert.AreEqual(1, result.Value.BlockedPeriods.Length);
        Assert.AreEqual(2, result.Value.ScheduledBookings.Length);
    }

    private static BookingAggregate CreateConfirmedBooking(string bookingId, DateTime startUtc, DateTime endUtc)
    {
        var createdUtc = startUtc.AddDays(-1);
        var booking = BookingAggregate.CreateInstantBooking(
            bookingId,
            "offering-1",
            "category-1",
            "Recurring home cleaning",
            "customer-1",
            "user-customer-1",
            "provider-1",
            "user-provider-1",
            "provider-clean",
            "Provider Clean",
            "CCS-WEST",
            new UtcDateTimeRange(startUtc, endUtc),
            BookingAddressSnapshot.Create("123 Main Street", null, "Caracas", "Distrito Capital", "1010", "VE", "Service").Value!,
            BookingPriceSnapshot.Create(new Money(80m, "USD"), "Fixed").Value!,
            "Customer note",
            $"instant:{bookingId}",
            createdUtc).Value!;
        booking.AcceptByProvider("Confirmed.", createdUtc.AddMinutes(10));
        return booking;
    }

    private static ProviderBookingProjection CreateProviderProjection()
        => new(
            "provider-1",
            "user-provider-1",
            "provider-clean",
            "Provider Clean",
            "Provider Clean LLC",
            [new ProviderCoverageSnapshot("CCS-WEST", "Caracas West")],
            true,
            true);

    private static ProviderAvailabilitySnapshot CreateProviderAvailability()
        => new(
            "provider-1",
            "user-provider-1",
            "provider-clean",
            "Provider Clean",
            "Provider Clean LLC",
            true,
            true,
            [new ProviderCoverageSnapshot("CCS-WEST", "Caracas West")],
            [
                new ProviderAvailabilityWindowSnapshot(DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(18, 0)),
                new ProviderAvailabilityWindowSnapshot(DayOfWeek.Wednesday, new TimeOnly(8, 0), new TimeOnly(18, 0))
            ],
            []);

    private static InstantBookingOfferingSnapshot CreateInstantOfferingSnapshot()
        => new(
            "offering-1",
            "provider-1",
            "user-provider-1",
            "provider-clean",
            "Provider Clean",
            "category-1",
            "Recurring home cleaning",
            "Fixed",
            80m,
            "USD",
            true,
            ["CCS-WEST"],
            [(int)DayOfWeek.Monday]);

    private static DateTime Utc(int year, int month, int day, int hour, int minute, int second)
        => DateTime.SpecifyKind(new DateTime(year, month, day, hour, minute, second), DateTimeKind.Utc);

    private sealed class FrozenTimeProvider(DateTime utcNow) : TimeProvider
    {
        private readonly DateTimeOffset now = new(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc));
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class InMemoryBookingRepository : IBookingRepository
    {
        private readonly Dictionary<string, BookingAggregate> bookings = new(StringComparer.OrdinalIgnoreCase);
        public int Count => bookings.Count;
        public Task<BookingAggregate?> GetByIdAsync(string bookingId, CancellationToken cancellationToken) => Task.FromResult(bookings.GetValueOrDefault(bookingId));
        public Task<BookingAggregate?> GetByQuoteIdAsync(string quoteId, CancellationToken cancellationToken) => Task.FromResult(bookings.Values.FirstOrDefault(item => string.Equals(item.QuoteId, quoteId, StringComparison.OrdinalIgnoreCase)));
        public Task<BookingAggregate?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken) => Task.FromResult(bookings.Values.FirstOrDefault(item => string.Equals(item.IdempotencyKey, idempotencyKey, StringComparison.OrdinalIgnoreCase)));
        public Task<IReadOnlyList<BookingAggregate>> ListForCustomerAsync(string customerId, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<BookingAggregate>>(bookings.Values.Where(item => string.Equals(item.CustomerId, customerId, StringComparison.OrdinalIgnoreCase)).ToArray());
        public Task<IReadOnlyList<BookingAggregate>> ListForProviderAsync(string providerId, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<BookingAggregate>>(bookings.Values.Where(item => string.Equals(item.ProviderId, providerId, StringComparison.OrdinalIgnoreCase)).ToArray());
        public Task<IReadOnlyList<BookingAggregate>> ListAllAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<BookingAggregate>>(bookings.Values.ToArray());
        public Task<IReadOnlyList<BookingAggregate>> ListProviderConflictsAsync(string providerId, UtcDateTimeRange scheduledWindow, string? excludeBookingId, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<BookingAggregate>>(bookings.Values.Where(item =>
                string.Equals(item.ProviderId, providerId, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(item.Id, excludeBookingId, StringComparison.OrdinalIgnoreCase)
                && item.Overlaps(scheduledWindow)).ToArray());
        public Task SaveAsync(BookingAggregate booking, CancellationToken cancellationToken) { bookings[booking.Id] = booking; return Task.CompletedTask; }
    }

    private sealed class InMemoryBookingActionRepository : IBookingActionRepository
    {
        private readonly Dictionary<string, BookingActionRecord> records = new(StringComparer.OrdinalIgnoreCase);
        public int Count => records.Count;
        public Task<BookingActionRecord?> GetByBookingActionAndIdempotencyKeyAsync(string bookingId, string actionName, string idempotencyKey, CancellationToken cancellationToken)
            => Task.FromResult(records.Values.FirstOrDefault(item =>
                string.Equals(item.BookingId, bookingId, StringComparison.OrdinalIgnoreCase)
                && string.Equals(item.ActionName, actionName, StringComparison.OrdinalIgnoreCase)
                && string.Equals(item.IdempotencyKey, idempotencyKey, StringComparison.OrdinalIgnoreCase)));
        public Task SaveAsync(BookingActionRecord actionRecord, CancellationToken cancellationToken) { records[actionRecord.Id] = actionRecord; return Task.CompletedTask; }
    }
}
