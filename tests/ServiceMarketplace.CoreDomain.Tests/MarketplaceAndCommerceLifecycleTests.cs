using ServiceMarketplace.Commerce.Domain;
using ServiceMarketplace.Booking.Domain;
using ServiceMarketplace.SharedKernel.Primitives;
using BookingAggregate = ServiceMarketplace.Booking.Domain.Booking;

namespace ServiceMarketplace.CoreDomain.Tests;

[TestClass]
public sealed class MarketplaceAndCommerceLifecycleTests
{
    [TestMethod]
    public void Booking_AcceptedQuote_Flows_Through_Stage07_Lifecycle()
    {
        var createdUtc = DateTime.SpecifyKind(new DateTime(2026, 4, 12, 9, 0, 0), DateTimeKind.Utc);
        var scheduledWindow = new UtcDateTimeRange(createdUtc.AddDays(1), createdUtc.AddDays(1).AddHours(2));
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
            scheduledWindow,
            BookingPriceSnapshot.Create(new Money(95m, "USD"), "Fixed").Value!,
            false,
            "Customer wants a morning visit.",
            "Provider confirmed the scope during quoting.",
            "booking-idempotency",
            createdUtc).Value!;

        var confirmResult = booking.ConfirmByCustomer(
            BookingAddressSnapshot.Create("123 Main Street", null, "Caracas", "Distrito Capital", "1010", "VE", "Service").Value!,
            "Please ring the front desk on arrival.",
            createdUtc.AddMinutes(5));
        var acceptResult = booking.AcceptByProvider("Provider accepted the visit.", createdUtc.AddMinutes(10));
        var startResult = booking.StartWork(createdUtc.AddDays(1));
        var completeResult = booking.CompleteWork("Service completed successfully.", ["evidence/photo-1"], createdUtc.AddDays(1).AddHours(2));

        Assert.IsTrue(confirmResult.IsSuccess);
        Assert.IsTrue(acceptResult.IsSuccess);
        Assert.IsTrue(startResult.IsSuccess);
        Assert.IsTrue(completeResult.IsSuccess);
        Assert.AreEqual(BookingStatus.Completed, booking.Status);
        Assert.AreEqual(5, booking.StatusHistory.Count);
        CollectionAssert.Contains(booking.CompletionEvidenceStorageKeys.ToArray(), "evidence/photo-1");
    }

    [TestMethod]
    public void PaymentTransaction_Must_Be_Authorized_Before_Capture_And_Can_Then_Be_Refunded()
    {
        var createdUtc = DateTime.UtcNow;
        var transaction = PaymentTransaction.Create(
            "payment-1",
            "customer-1",
            "provider-1",
            "booking-1",
            null,
            "idem-1",
            "pi_123",
            new Money(120m, "USD"),
            new Money(20m, "USD"),
            createdUtc).Value!;

        var prematureCapture = transaction.Capture(createdUtc.AddMinutes(1));
        Assert.IsTrue(prematureCapture.IsFailure);
        Assert.AreEqual("commerce.payment_transaction.invalid_state", prematureCapture.Error.Code);

        Assert.IsTrue(transaction.Authorize(createdUtc.AddMinutes(2)).IsSuccess);
        Assert.IsTrue(transaction.Capture(createdUtc.AddMinutes(3)).IsSuccess);
        Assert.IsTrue(transaction.Refund(createdUtc.AddMinutes(4)).IsSuccess);
        Assert.AreEqual(PaymentTransactionStatus.Refunded, transaction.Status);
        Assert.AreEqual(100m, transaction.NetAmount.Amount);
    }
}
