using ServiceMarketplace.SharedKernel.Primitives;
using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.Marketplace.Domain;

public sealed class QuoteRequest
{
    private readonly List<string> requestedProviderIds = [];

    private QuoteRequest(string id, string customerId, string categoryId, string coverageZoneCode, string summary, UtcDateTimeRange requestedServiceWindow, QuoteRequestStatus status, string idempotencyKey, IEnumerable<string> requestedProviderIds, DateTime createdUtc, DateTime updatedUtc, DateTime? closedUtc)
    {
        Id = id;
        CustomerId = customerId;
        CategoryId = categoryId;
        CoverageZoneCode = coverageZoneCode;
        Summary = summary;
        RequestedServiceWindow = requestedServiceWindow;
        Status = status;
        IdempotencyKey = idempotencyKey;
        this.requestedProviderIds.AddRange(requestedProviderIds);
        CreatedUtc = createdUtc;
        UpdatedUtc = updatedUtc;
        ClosedUtc = closedUtc;
    }

    public string Id { get; }
    public string CustomerId { get; }
    public string CategoryId { get; }
    public string CoverageZoneCode { get; }
    public string Summary { get; }
    public UtcDateTimeRange RequestedServiceWindow { get; }
    public QuoteRequestStatus Status { get; private set; }
    public string IdempotencyKey { get; }
    public IReadOnlyCollection<string> RequestedProviderIds => requestedProviderIds;
    public DateTime CreatedUtc { get; }
    public DateTime UpdatedUtc { get; private set; }
    public DateTime? ClosedUtc { get; private set; }

    public static Result<QuoteRequest> Create(string id, string customerId, string categoryId, string coverageZoneCode, string summary, UtcDateTimeRange requestedServiceWindow, string idempotencyKey, IEnumerable<string> requestedProviderIds, DateTime createdUtc)
    {
        if (new[] { id, customerId, categoryId, coverageZoneCode, summary, idempotencyKey }.Any(string.IsNullOrWhiteSpace))
        {
            return Result<QuoteRequest>.Failure(new Error("marketplace.quote_request.required", "Quote request metadata is incomplete."));
        }

        if (createdUtc.Kind != DateTimeKind.Utc)
        {
            return Result<QuoteRequest>.Failure(new Error("marketplace.quote_request.created_utc_required", "Quote request timestamps must use UTC."));
        }

        return Result<QuoteRequest>.Success(new QuoteRequest(id.Trim(), customerId.Trim(), categoryId.Trim(), coverageZoneCode.Trim().ToUpperInvariant(), summary.Trim(), requestedServiceWindow, QuoteRequestStatus.Open, idempotencyKey.Trim(), requestedProviderIds.Where(value => !string.IsNullOrWhiteSpace(value)).Select(value => value.Trim()).Distinct(StringComparer.OrdinalIgnoreCase), createdUtc, createdUtc, null));
    }

    public Result Close(DateTime closedUtc)
    {
        if (closedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("marketplace.quote_request.closed_utc_required", "Quote request closure must use UTC."));
        }

        if (Status is QuoteRequestStatus.Cancelled or QuoteRequestStatus.Fulfilled or QuoteRequestStatus.Expired)
        {
            return Result.Failure(new Error("marketplace.quote_request.closed", "Quote request is already closed."));
        }

        Status = QuoteRequestStatus.Fulfilled;
        ClosedUtc = closedUtc;
        UpdatedUtc = closedUtc;
        return Result.Success();
    }

    public Result Cancel(DateTime cancelledUtc)
    {
        if (cancelledUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("marketplace.quote_request.cancel_utc_required", "Quote request cancellation must use UTC."));
        }

        if (Status == QuoteRequestStatus.Fulfilled)
        {
            return Result.Failure(new Error("marketplace.quote_request.fulfilled", "Fulfilled quote requests cannot be cancelled."));
        }

        Status = QuoteRequestStatus.Cancelled;
        ClosedUtc = cancelledUtc;
        UpdatedUtc = cancelledUtc;
        return Result.Success();
    }
}

public sealed class Quote
{
    private Quote(string id, string quoteRequestId, string providerId, string customerId, Money quotedAmount, UtcDateTimeRange proposedServiceWindow, QuoteStatus status, DateTime expiresAtUtc, DateTime createdUtc, DateTime updatedUtc, DateTime? acceptedUtc)
    {
        Id = id;
        QuoteRequestId = quoteRequestId;
        ProviderId = providerId;
        CustomerId = customerId;
        QuotedAmount = quotedAmount;
        ProposedServiceWindow = proposedServiceWindow;
        Status = status;
        ExpiresAtUtc = expiresAtUtc;
        CreatedUtc = createdUtc;
        UpdatedUtc = updatedUtc;
        AcceptedUtc = acceptedUtc;
    }

    public string Id { get; }
    public string QuoteRequestId { get; }
    public string ProviderId { get; }
    public string CustomerId { get; }
    public Money QuotedAmount { get; private set; }
    public UtcDateTimeRange ProposedServiceWindow { get; private set; }
    public QuoteStatus Status { get; private set; }
    public DateTime ExpiresAtUtc { get; private set; }
    public DateTime CreatedUtc { get; }
    public DateTime UpdatedUtc { get; private set; }
    public DateTime? AcceptedUtc { get; private set; }

    public static Result<Quote> Create(string id, string quoteRequestId, string providerId, string customerId, Money quotedAmount, UtcDateTimeRange proposedServiceWindow, DateTime expiresAtUtc, DateTime createdUtc)
    {
        if (new[] { id, quoteRequestId, providerId, customerId }.Any(string.IsNullOrWhiteSpace))
        {
            return Result<Quote>.Failure(new Error("marketplace.quote.required", "Quote metadata is incomplete."));
        }

        if (createdUtc.Kind != DateTimeKind.Utc || expiresAtUtc.Kind != DateTimeKind.Utc)
        {
            return Result<Quote>.Failure(new Error("marketplace.quote.utc_required", "Quote timestamps must use UTC."));
        }

        if (expiresAtUtc <= createdUtc)
        {
            return Result<Quote>.Failure(new Error("marketplace.quote.expiry_invalid", "Quote expiry must be after creation."));
        }

        return Result<Quote>.Success(new Quote(id.Trim(), quoteRequestId.Trim(), providerId.Trim(), customerId.Trim(), quotedAmount, proposedServiceWindow, QuoteStatus.Submitted, expiresAtUtc, createdUtc, createdUtc, null));
    }

    public Result Accept(DateTime acceptedUtc)
    {
        if (acceptedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("marketplace.quote.accept_utc_required", "Quote acceptance must use UTC."));
        }

        if (acceptedUtc > ExpiresAtUtc)
        {
            return Result.Failure(new Error("marketplace.quote.expired", "Expired quotes cannot be accepted."));
        }

        if (Status != QuoteStatus.Submitted)
        {
            return Result.Failure(new Error("marketplace.quote.invalid_state", "Only submitted quotes can be accepted."));
        }

        Status = QuoteStatus.Accepted;
        AcceptedUtc = acceptedUtc;
        UpdatedUtc = acceptedUtc;
        return Result.Success();
    }

    public Result Decline(DateTime declinedUtc)
    {
        if (declinedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("marketplace.quote.decline_utc_required", "Quote decline operations must use UTC."));
        }

        if (Status != QuoteStatus.Submitted)
        {
            return Result.Failure(new Error("marketplace.quote.invalid_state", "Only submitted quotes can be declined."));
        }

        Status = QuoteStatus.Declined;
        UpdatedUtc = declinedUtc;
        return Result.Success();
    }
}

public sealed class Booking
{
    private readonly List<BookingStatusHistory> history = [];

    private Booking(string id, string quoteId, string quoteRequestId, string customerId, string providerId, UtcDateTimeRange scheduledWindow, BookingStatus status, IEnumerable<BookingStatusHistory> history, DateTime createdUtc, DateTime updatedUtc, string? idempotencyKey)
    {
        Id = id;
        QuoteId = quoteId;
        QuoteRequestId = quoteRequestId;
        CustomerId = customerId;
        ProviderId = providerId;
        ScheduledWindow = scheduledWindow;
        Status = status;
        this.history.AddRange(history);
        CreatedUtc = createdUtc;
        UpdatedUtc = updatedUtc;
        IdempotencyKey = idempotencyKey;
    }

    public string Id { get; }
    public string QuoteId { get; }
    public string QuoteRequestId { get; }
    public string CustomerId { get; }
    public string ProviderId { get; }
    public UtcDateTimeRange ScheduledWindow { get; private set; }
    public BookingStatus Status { get; private set; }
    public IReadOnlyCollection<BookingStatusHistory> History => history;
    public DateTime CreatedUtc { get; }
    public DateTime UpdatedUtc { get; private set; }
    public string? IdempotencyKey { get; }

    public static Result<Booking> Create(string id, string quoteId, string quoteRequestId, string customerId, string providerId, UtcDateTimeRange scheduledWindow, string? idempotencyKey, DateTime createdUtc)
    {
        if (new[] { id, quoteId, quoteRequestId, customerId, providerId }.Any(string.IsNullOrWhiteSpace))
        {
            return Result<Booking>.Failure(new Error("marketplace.booking.required", "Booking metadata is incomplete."));
        }

        if (createdUtc.Kind != DateTimeKind.Utc)
        {
            return Result<Booking>.Failure(new Error("marketplace.booking.created_utc_required", "Booking timestamps must use UTC."));
        }

        var initialHistory = new[] { new BookingStatusHistory(BookingStatus.PendingConfirmation, "system", "Booking created from accepted quote.", createdUtc) };
        return Result<Booking>.Success(new Booking(id.Trim(), quoteId.Trim(), quoteRequestId.Trim(), customerId.Trim(), providerId.Trim(), scheduledWindow, BookingStatus.PendingConfirmation, initialHistory, createdUtc, createdUtc, string.IsNullOrWhiteSpace(idempotencyKey) ? null : idempotencyKey.Trim()));
    }

    public Result Confirm(DateTime confirmedUtc, string changedByUserId) => TransitionTo(BookingStatus.Confirmed, confirmedUtc, changedByUserId, "Booking confirmed.", BookingStatus.PendingConfirmation);
    public Result Start(DateTime startedUtc, string changedByUserId) => TransitionTo(BookingStatus.InProgress, startedUtc, changedByUserId, "Service started.", BookingStatus.Confirmed);
    public Result Complete(DateTime completedUtc, string changedByUserId) => TransitionTo(BookingStatus.Completed, completedUtc, changedByUserId, "Service completed.", BookingStatus.InProgress);

    public Result Cancel(DateTime cancelledUtc, string changedByUserId, string reason)
    {
        if (Status is BookingStatus.Completed or BookingStatus.Cancelled)
        {
            return Result.Failure(new Error("marketplace.booking.invalid_state", "Completed or cancelled bookings cannot be cancelled again."));
        }

        return TransitionTo(BookingStatus.Cancelled, cancelledUtc, changedByUserId, reason, Status);
    }

    private Result TransitionTo(BookingStatus nextStatus, DateTime changedUtc, string changedByUserId, string reason, BookingStatus expectedCurrentStatus)
    {
        if (changedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("marketplace.booking.utc_required", "Booking state transitions must use UTC."));
        }

        if (string.IsNullOrWhiteSpace(changedByUserId) || string.IsNullOrWhiteSpace(reason))
        {
            return Result.Failure(new Error("marketplace.booking.change_required", "Booking changes must include the acting user and reason."));
        }

        if (Status != expectedCurrentStatus && nextStatus != BookingStatus.Cancelled)
        {
            return Result.Failure(new Error("marketplace.booking.invalid_state", $"Booking must be {expectedCurrentStatus} before transitioning to {nextStatus}."));
        }

        Status = nextStatus;
        history.Add(new BookingStatusHistory(nextStatus, changedByUserId.Trim(), reason.Trim(), changedUtc));
        UpdatedUtc = changedUtc;
        return Result.Success();
    }
}

public sealed record BookingStatusHistory
{
    public BookingStatusHistory(BookingStatus status, string changedByUserId, string reason, DateTime changedUtc)
    {
        Status = status;
        ChangedByUserId = string.IsNullOrWhiteSpace(changedByUserId) ? throw new ArgumentException("Changed by user id is required.", nameof(changedByUserId)) : changedByUserId.Trim();
        Reason = string.IsNullOrWhiteSpace(reason) ? throw new ArgumentException("Booking history reason is required.", nameof(reason)) : reason.Trim();
        ChangedUtc = changedUtc.Kind != DateTimeKind.Utc ? throw new ArgumentException("Booking history timestamps must use UTC.", nameof(changedUtc)) : changedUtc;
    }

    public BookingStatus Status { get; }
    public string ChangedByUserId { get; }
    public string Reason { get; }
    public DateTime ChangedUtc { get; }
}

public enum QuoteRequestStatus
{
    Open = 1,
    Fulfilled = 2,
    Cancelled = 3,
    Expired = 4
}

public enum QuoteStatus
{
    Submitted = 1,
    Accepted = 2,
    Declined = 3,
    Expired = 4
}

public enum BookingStatus
{
    PendingConfirmation = 1,
    Confirmed = 2,
    InProgress = 3,
    Completed = 4,
    Cancelled = 5,
    Disputed = 6
}
