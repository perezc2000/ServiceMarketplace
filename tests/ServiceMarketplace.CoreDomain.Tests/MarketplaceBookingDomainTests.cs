using ServiceMarketplace.Booking.Domain;
using ServiceMarketplace.SharedKernel.Primitives;
using BookingAggregate = ServiceMarketplace.Booking.Domain.Booking;

namespace ServiceMarketplace.CoreDomain.Tests;

[TestClass]
public sealed class MarketplaceBookingDomainTests
{
    [TestMethod]
    public void CreateInstantBooking_Requires_Offering_And_Address()
    {
        var createdUtc = DateTime.SpecifyKind(new DateTime(2026, 4, 12, 10, 0, 0), DateTimeKind.Utc);
        var result = BookingAggregate.CreateInstantBooking(
            "booking-1",
            "",
            "category-1",
            "Recurring home cleaning",
            "customer-1",
            "user-customer-1",
            "provider-1",
            "user-provider-1",
            "provider-clean",
            "Provider Clean",
            "CCS-WEST",
            new UtcDateTimeRange(createdUtc.AddDays(1), createdUtc.AddDays(1).AddHours(2)),
            BookingAddressSnapshot.Create("123 Main Street", null, "Caracas", "Distrito Capital", "1010", "VE", "Service").Value!,
            BookingPriceSnapshot.Create(new Money(80m, "USD"), "Fixed").Value!,
            "Customer note",
            "instant-booking-idem",
            createdUtc);

        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual("marketplace.booking.offering_required", result.Error!.Code);
    }

    [TestMethod]
    public void Booking_Reschedule_Requires_Other_Actor_To_Respond()
    {
        var createdUtc = DateTime.SpecifyKind(new DateTime(2026, 4, 12, 10, 0, 0), DateTimeKind.Utc);
        var booking = CreateConfirmedInstantBooking(createdUtc);
        var proposedWindow = new UtcDateTimeRange(createdUtc.AddDays(2), createdUtc.AddDays(2).AddHours(2));

        var proposeResult = booking.ProposeReschedule(BookingActor.Customer, proposedWindow, "Need a later window.", createdUtc.AddMinutes(15));
        var invalidAccept = booking.AcceptReschedule(BookingActor.Customer, createdUtc.AddMinutes(20));
        var validAccept = booking.AcceptReschedule(BookingActor.Provider, createdUtc.AddMinutes(25));

        Assert.IsTrue(proposeResult.IsSuccess);
        Assert.IsTrue(invalidAccept.IsFailure);
        Assert.AreEqual("marketplace.booking.reschedule_forbidden", invalidAccept.Error!.Code);
        Assert.IsTrue(validAccept.IsSuccess);
        Assert.AreEqual(BookingStatus.Confirmed, booking.Status);
        Assert.AreEqual(proposedWindow.StartsAtUtc, booking.ScheduledWindow.StartsAtUtc);
    }

    [TestMethod]
    public void Booking_CompleteWork_Requires_Summary_Or_Evidence()
    {
        var createdUtc = DateTime.SpecifyKind(new DateTime(2026, 4, 12, 10, 0, 0), DateTimeKind.Utc);
        var booking = CreateConfirmedInstantBooking(createdUtc);
        Assert.IsTrue(booking.StartWork(createdUtc.AddDays(1)).IsSuccess);

        var completeResult = booking.CompleteWork(null, [], createdUtc.AddDays(1).AddHours(1));

        Assert.IsTrue(completeResult.IsFailure);
        Assert.AreEqual("marketplace.booking.completion_invalid", completeResult.Error!.Code);
    }

    [TestMethod]
    public void Booking_Overlap_Ignores_Cancelled_Bookings()
    {
        var createdUtc = DateTime.SpecifyKind(new DateTime(2026, 4, 12, 10, 0, 0), DateTimeKind.Utc);
        var booking = CreateConfirmedInstantBooking(createdUtc);
        Assert.IsTrue(booking.CancelByCustomer("Plans changed.", createdUtc.AddMinutes(30)).IsSuccess);

        var overlaps = booking.Overlaps(new UtcDateTimeRange(createdUtc.AddDays(1).AddMinutes(30), createdUtc.AddDays(1).AddHours(1)));

        Assert.IsFalse(overlaps);
    }

    private static BookingAggregate CreateConfirmedInstantBooking(DateTime createdUtc)
    {
        var booking = BookingAggregate.CreateInstantBooking(
            "booking-1",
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
            new UtcDateTimeRange(createdUtc.AddDays(1), createdUtc.AddDays(1).AddHours(2)),
            BookingAddressSnapshot.Create("123 Main Street", null, "Caracas", "Distrito Capital", "1010", "VE", "Service").Value!,
            BookingPriceSnapshot.Create(new Money(80m, "USD"), "Fixed").Value!,
            "Customer note",
            "instant-booking-idem",
            createdUtc).Value!;

        Assert.IsTrue(booking.AcceptByProvider("Confirmed.", createdUtc.AddMinutes(10)).IsSuccess);
        return booking;
    }
}
