using ServiceMarketplace.SharedKernel.Primitives;
using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.Commerce.Domain;

public sealed class PaymentTransaction
{
    private PaymentTransaction(string id, string payerCustomerId, string payeeProviderId, string? bookingId, string? customerSubscriptionId, string idempotencyKey, string? externalReference, Money grossAmount, Money platformFee, PaymentTransactionStatus status, DateTime createdUtc, DateTime updatedUtc, DateTime? authorizedUtc, DateTime? capturedUtc, DateTime? refundedUtc)
    {
        Id = id;
        PayerCustomerId = payerCustomerId;
        PayeeProviderId = payeeProviderId;
        BookingId = bookingId;
        CustomerSubscriptionId = customerSubscriptionId;
        IdempotencyKey = idempotencyKey;
        ExternalReference = externalReference;
        GrossAmount = grossAmount;
        PlatformFee = platformFee;
        NetAmount = grossAmount.Subtract(platformFee);
        Status = status;
        CreatedUtc = createdUtc;
        UpdatedUtc = updatedUtc;
        AuthorizedUtc = authorizedUtc;
        CapturedUtc = capturedUtc;
        RefundedUtc = refundedUtc;
    }

    public string Id { get; }
    public string PayerCustomerId { get; }
    public string PayeeProviderId { get; }
    public string? BookingId { get; }
    public string? CustomerSubscriptionId { get; }
    public string IdempotencyKey { get; }
    public string? ExternalReference { get; }
    public Money GrossAmount { get; }
    public Money PlatformFee { get; }
    public Money NetAmount { get; }
    public PaymentTransactionStatus Status { get; private set; }
    public DateTime CreatedUtc { get; }
    public DateTime UpdatedUtc { get; private set; }
    public DateTime? AuthorizedUtc { get; private set; }
    public DateTime? CapturedUtc { get; private set; }
    public DateTime? RefundedUtc { get; private set; }

    public static Result<PaymentTransaction> Create(string id, string payerCustomerId, string payeeProviderId, string? bookingId, string? customerSubscriptionId, string idempotencyKey, string? externalReference, Money grossAmount, Money platformFee, DateTime createdUtc)
    {
        if (new[] { id, payerCustomerId, payeeProviderId, idempotencyKey }.Any(string.IsNullOrWhiteSpace))
        {
            return Result<PaymentTransaction>.Failure(new Error("commerce.payment_transaction.required", "Payment transaction metadata is incomplete."));
        }

        if (createdUtc.Kind != DateTimeKind.Utc)
        {
            return Result<PaymentTransaction>.Failure(new Error("commerce.payment_transaction.created_utc_required", "Payment transaction timestamps must use UTC."));
        }

        if (platformFee.Amount > grossAmount.Amount)
        {
            return Result<PaymentTransaction>.Failure(new Error("commerce.payment_transaction.fee_invalid", "Platform fee cannot exceed the gross transaction amount."));
        }

        return Result<PaymentTransaction>.Success(new PaymentTransaction(id.Trim(), payerCustomerId.Trim(), payeeProviderId.Trim(), string.IsNullOrWhiteSpace(bookingId) ? null : bookingId.Trim(), string.IsNullOrWhiteSpace(customerSubscriptionId) ? null : customerSubscriptionId.Trim(), idempotencyKey.Trim(), string.IsNullOrWhiteSpace(externalReference) ? null : externalReference.Trim(), grossAmount, platformFee, PaymentTransactionStatus.Created, createdUtc, createdUtc, null, null, null));
    }

    public Result Authorize(DateTime authorizedUtc)
    {
        if (authorizedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("commerce.payment_transaction.authorize_utc_required", "Payment authorization timestamps must use UTC."));
        }

        if (Status != PaymentTransactionStatus.Created)
        {
            return Result.Failure(new Error("commerce.payment_transaction.invalid_state", "Only newly created transactions can be authorized."));
        }

        Status = PaymentTransactionStatus.Authorized;
        AuthorizedUtc = authorizedUtc;
        UpdatedUtc = authorizedUtc;
        return Result.Success();
    }

    public Result Capture(DateTime capturedUtc)
    {
        if (capturedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("commerce.payment_transaction.capture_utc_required", "Payment capture timestamps must use UTC."));
        }

        if (Status != PaymentTransactionStatus.Authorized)
        {
            return Result.Failure(new Error("commerce.payment_transaction.invalid_state", "Only authorized transactions can be captured."));
        }

        Status = PaymentTransactionStatus.Captured;
        CapturedUtc = capturedUtc;
        UpdatedUtc = capturedUtc;
        return Result.Success();
    }

    public Result Refund(DateTime refundedUtc)
    {
        if (refundedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("commerce.payment_transaction.refund_utc_required", "Refund timestamps must use UTC."));
        }

        if (Status != PaymentTransactionStatus.Captured)
        {
            return Result.Failure(new Error("commerce.payment_transaction.invalid_state", "Only captured transactions can be refunded."));
        }

        Status = PaymentTransactionStatus.Refunded;
        RefundedUtc = refundedUtc;
        UpdatedUtc = refundedUtc;
        return Result.Success();
    }

    public Result Fail(DateTime failedUtc)
    {
        if (failedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("commerce.payment_transaction.fail_utc_required", "Failure timestamps must use UTC."));
        }

        Status = PaymentTransactionStatus.Failed;
        UpdatedUtc = failedUtc;
        return Result.Success();
    }

    public Result MarkDisputed(DateTime disputedUtc)
    {
        if (disputedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("commerce.payment_transaction.dispute_utc_required", "Dispute timestamps must use UTC."));
        }

        if (Status != PaymentTransactionStatus.Captured)
        {
            return Result.Failure(new Error("commerce.payment_transaction.invalid_state", "Only captured transactions can enter dispute."));
        }

        Status = PaymentTransactionStatus.Disputed;
        UpdatedUtc = disputedUtc;
        return Result.Success();
    }
}

public sealed class Payout
{
    private readonly List<string> paymentTransactionIds = [];

    private Payout(string id, string providerId, Money amount, IEnumerable<string> paymentTransactionIds, PayoutStatus status, string? externalReference, DateTime createdUtc, DateTime updatedUtc, DateTime? completedUtc)
    {
        Id = id;
        ProviderId = providerId;
        Amount = amount;
        this.paymentTransactionIds.AddRange(paymentTransactionIds);
        Status = status;
        ExternalReference = externalReference;
        CreatedUtc = createdUtc;
        UpdatedUtc = updatedUtc;
        CompletedUtc = completedUtc;
    }

    public string Id { get; }
    public string ProviderId { get; }
    public Money Amount { get; }
    public IReadOnlyCollection<string> PaymentTransactionIds => paymentTransactionIds;
    public PayoutStatus Status { get; private set; }
    public string? ExternalReference { get; }
    public DateTime CreatedUtc { get; }
    public DateTime UpdatedUtc { get; private set; }
    public DateTime? CompletedUtc { get; private set; }

    public static Result<Payout> Create(string id, string providerId, Money amount, IEnumerable<string> paymentTransactionIds, string? externalReference, DateTime createdUtc)
    {
        if (new[] { id, providerId }.Any(string.IsNullOrWhiteSpace))
        {
            return Result<Payout>.Failure(new Error("commerce.payout.required", "Payout metadata is incomplete."));
        }

        if (createdUtc.Kind != DateTimeKind.Utc)
        {
            return Result<Payout>.Failure(new Error("commerce.payout.created_utc_required", "Payout timestamps must use UTC."));
        }

        var transactionIds = paymentTransactionIds.Where(value => !string.IsNullOrWhiteSpace(value)).Select(value => value.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (transactionIds.Length == 0)
        {
            return Result<Payout>.Failure(new Error("commerce.payout.transactions_required", "At least one source payment transaction is required for a payout."));
        }

        return Result<Payout>.Success(new Payout(id.Trim(), providerId.Trim(), amount, transactionIds, PayoutStatus.Pending, string.IsNullOrWhiteSpace(externalReference) ? null : externalReference.Trim(), createdUtc, createdUtc, null));
    }

    public Result MarkInTransit(DateTime updatedUtc)
    {
        if (updatedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("commerce.payout.updated_utc_required", "Payout updates must use UTC."));
        }

        Status = PayoutStatus.InTransit;
        UpdatedUtc = updatedUtc;
        return Result.Success();
    }

    public Result Complete(DateTime completedUtc)
    {
        if (completedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("commerce.payout.completed_utc_required", "Payout completion timestamps must use UTC."));
        }

        Status = PayoutStatus.Completed;
        UpdatedUtc = completedUtc;
        CompletedUtc = completedUtc;
        return Result.Success();
    }

    public Result Fail(DateTime failedUtc)
    {
        if (failedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("commerce.payout.failed_utc_required", "Payout failure timestamps must use UTC."));
        }

        Status = PayoutStatus.Failed;
        UpdatedUtc = failedUtc;
        return Result.Success();
    }
}

public sealed class Dispute
{
    private Dispute(string id, string paymentTransactionId, string reasonCode, string openedByPartyId, DisputeStatus status, DateTime openedUtc, DateTime updatedUtc, DateTime? resolvedUtc)
    {
        Id = id;
        PaymentTransactionId = paymentTransactionId;
        ReasonCode = reasonCode;
        OpenedByPartyId = openedByPartyId;
        Status = status;
        OpenedUtc = openedUtc;
        UpdatedUtc = updatedUtc;
        ResolvedUtc = resolvedUtc;
    }

    public string Id { get; }
    public string PaymentTransactionId { get; }
    public string ReasonCode { get; }
    public string OpenedByPartyId { get; }
    public DisputeStatus Status { get; private set; }
    public DateTime OpenedUtc { get; }
    public DateTime UpdatedUtc { get; private set; }
    public DateTime? ResolvedUtc { get; private set; }

    public static Result<Dispute> Create(string id, string paymentTransactionId, string reasonCode, string openedByPartyId, DateTime openedUtc)
    {
        if (new[] { id, paymentTransactionId, reasonCode, openedByPartyId }.Any(string.IsNullOrWhiteSpace))
        {
            return Result<Dispute>.Failure(new Error("commerce.dispute.required", "Dispute metadata is incomplete."));
        }

        if (openedUtc.Kind != DateTimeKind.Utc)
        {
            return Result<Dispute>.Failure(new Error("commerce.dispute.opened_utc_required", "Dispute timestamps must use UTC."));
        }

        return Result<Dispute>.Success(new Dispute(id.Trim(), paymentTransactionId.Trim(), reasonCode.Trim().ToUpperInvariant(), openedByPartyId.Trim(), DisputeStatus.Open, openedUtc, openedUtc, null));
    }

    public Result Resolve(DateTime resolvedUtc)
    {
        if (resolvedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("commerce.dispute.resolved_utc_required", "Dispute resolution timestamps must use UTC."));
        }

        Status = DisputeStatus.Resolved;
        UpdatedUtc = resolvedUtc;
        ResolvedUtc = resolvedUtc;
        return Result.Success();
    }

    public Result Reject(DateTime reviewedUtc)
    {
        if (reviewedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("commerce.dispute.reviewed_utc_required", "Dispute review timestamps must use UTC."));
        }

        Status = DisputeStatus.Rejected;
        UpdatedUtc = reviewedUtc;
        ResolvedUtc = reviewedUtc;
        return Result.Success();
    }
}

public enum PaymentTransactionStatus
{
    Created = 1,
    Authorized = 2,
    Captured = 3,
    Refunded = 4,
    Disputed = 5,
    Failed = 6
}

public enum PayoutStatus
{
    Pending = 1,
    InTransit = 2,
    Completed = 3,
    Failed = 4
}

public enum DisputeStatus
{
    Open = 1,
    UnderReview = 2,
    Resolved = 3,
    Rejected = 4
}



