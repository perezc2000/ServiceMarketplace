using ServiceMarketplace.Commerce.Domain;
using ServiceMarketplace.Marketplace.Domain;
using ServiceMarketplace.SharedKernel.Primitives;

namespace ServiceMarketplace.CoreDomain.Tests;

[TestClass]
public sealed class MarketplaceAndCommerceLifecycleTests
{
    [TestMethod]
    public void Booking_Remains_PendingConfirmation_Only_In_Stage06()
    {
        var createdUtc = DateTime.UtcNow;
        var booking = Booking.Create(
            "booking-1",
            "quote-1",
            "request-1",
            "customer-1",
            "provider-1",
            new UtcDateTimeRange(createdUtc.AddHours(2), createdUtc.AddHours(4)),
            "booking-idempotency",
            createdUtc).Value!;

        var rehydrateResult = Booking.Rehydrate(
            booking.Id,
            booking.QuoteId,
            booking.QuoteRequestId,
            booking.CustomerId,
            booking.ProviderId,
            booking.ScheduledWindow,
            BookingStatus.PendingConfirmation,
            booking.CreatedUtc,
            booking.IdempotencyKey);

        Assert.AreEqual(BookingStatus.PendingConfirmation, booking.Status);
        Assert.IsTrue(rehydrateResult.IsSuccess);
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
