using ServiceMarketplace.Marketplace.Domain;
using ServiceMarketplace.SharedKernel.Primitives;
using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.CoreDomain.Tests;

[TestClass]
public sealed class MarketplaceQuoteDomainTests
{
    [TestMethod]
    public void QuoteRequest_Create_RejectsMissingProviders()
    {
        var result = QuoteRequest.Create(
            "request-1",
            "customer-1",
            "user-customer-1",
            "category-1",
            null,
            "ccs-west",
            new UtcDateTimeRange(
                DateTime.SpecifyKind(new DateTime(2026, 4, 12, 12, 0, 0), DateTimeKind.Utc),
                DateTime.SpecifyKind(new DateTime(2026, 4, 12, 14, 0, 0), DateTimeKind.Utc)),
            "Need a recurring residential cleaning visit for a two-bedroom apartment next week.",
            QuoteRequestUrgency.Standard,
            50m,
            120m,
            "usd",
            "req-key-1",
            [],
            [],
            [],
            DateTime.SpecifyKind(new DateTime(2026, 4, 11, 10, 0, 0), DateTimeKind.Utc),
            DateTime.SpecifyKind(new DateTime(2026, 4, 18, 10, 0, 0), DateTimeKind.Utc));

        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual("marketplace.quote_request.providers_required", result.Error!.Code);
    }

    [TestMethod]
    public void QuoteRequest_Lifecycle_PreventsAcceptanceAfterCancellation()
    {
        var request = CreateValidQuoteRequest().Value!;
        var cancelledUtc = DateTime.SpecifyKind(new DateTime(2026, 4, 11, 11, 0, 0), DateTimeKind.Utc);

        var cancelResult = request.Cancel(cancelledUtc);
        var acceptResult = request.AcceptQuote("quote-1", cancelledUtc.AddMinutes(5));

        Assert.IsTrue(cancelResult.IsSuccess);
        Assert.IsTrue(acceptResult.IsFailure);
        Assert.AreEqual("marketplace.quote_request.closed", acceptResult.Error!.Code);
    }

    [TestMethod]
    public void Quote_Create_RejectsNonPositivePrice()
    {
        var result = Quote.Create(
            "quote-1",
            "request-1",
            "provider-1",
            "user-provider-1",
            "customer-1",
            "user-customer-1",
            new Money(0m, "USD"),
            new UtcDateTimeRange(
                DateTime.SpecifyKind(new DateTime(2026, 4, 13, 12, 0, 0), DateTimeKind.Utc),
                DateTime.SpecifyKind(new DateTime(2026, 4, 13, 14, 0, 0), DateTimeKind.Utc)),
            "We can inspect and complete this service in one visit.",
            false,
            "quote-key-1",
            DateTime.SpecifyKind(new DateTime(2026, 4, 11, 12, 0, 0), DateTimeKind.Utc));

        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual("marketplace.quote.price_invalid", result.Error!.Code);
    }

    [TestMethod]
    public void Quote_StateTransitions_AreExplicit_AndGuarded()
    {
        var submittedUtc = DateTime.SpecifyKind(new DateTime(2026, 4, 11, 12, 0, 0), DateTimeKind.Utc);
        var quote = Quote.Create(
            "quote-1",
            "request-1",
            "provider-1",
            "user-provider-1",
            "customer-1",
            "user-customer-1",
            new Money(95m, "USD"),
            new UtcDateTimeRange(
                DateTime.SpecifyKind(new DateTime(2026, 4, 13, 12, 0, 0), DateTimeKind.Utc),
                DateTime.SpecifyKind(new DateTime(2026, 4, 13, 14, 0, 0), DateTimeKind.Utc)),
            "We can complete this service within a single afternoon appointment.",
            true,
            "quote-key-1",
            submittedUtc).Value!;

        var acceptResult = quote.Accept(submittedUtc.AddMinutes(30));
        var expireAfterAccept = quote.Expire(submittedUtc.AddMinutes(45));

        Assert.IsTrue(acceptResult.IsSuccess);
        Assert.AreEqual(QuoteStatus.Accepted, quote.Status);
        Assert.IsTrue(expireAfterAccept.IsFailure);
        Assert.AreEqual("marketplace.quote.invalid_state", expireAfterAccept.Error!.Code);
    }

    [TestMethod]
    public void Booking_Rehydrate_Rejects_States_Beyond_PendingConfirmation()
    {
        var createdUtc = DateTime.SpecifyKind(new DateTime(2026, 4, 11, 12, 0, 0), DateTimeKind.Utc);
        var result = Booking.Rehydrate(
            "booking-1",
            "quote-1",
            "request-1",
            "customer-1",
            "provider-1",
            new UtcDateTimeRange(createdUtc.AddDays(1), createdUtc.AddDays(1).AddHours(2)),
            (BookingStatus)99,
            createdUtc,
            "accept-key-1");

        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual("marketplace.booking.status_invalid", result.Error!.Code);
    }

    private static Result<QuoteRequest> CreateValidQuoteRequest()
        => QuoteRequest.Create(
            "request-1",
            "customer-1",
            "user-customer-1",
            "category-1",
            null,
            "ccs-west",
            new UtcDateTimeRange(
                DateTime.SpecifyKind(new DateTime(2026, 4, 12, 12, 0, 0), DateTimeKind.Utc),
                DateTime.SpecifyKind(new DateTime(2026, 4, 12, 14, 0, 0), DateTimeKind.Utc)),
            "Need a recurring residential cleaning visit for a two-bedroom apartment next week.",
            QuoteRequestUrgency.Standard,
            50m,
            120m,
            "usd",
            "req-key-1",
            ["provider-1"],
            ["user-provider-1"],
            [],
            DateTime.SpecifyKind(new DateTime(2026, 4, 11, 10, 0, 0), DateTimeKind.Utc),
            DateTime.SpecifyKind(new DateTime(2026, 4, 18, 10, 0, 0), DateTimeKind.Utc));
}
