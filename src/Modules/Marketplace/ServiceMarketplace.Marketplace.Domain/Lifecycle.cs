using ServiceMarketplace.SharedKernel.Primitives;
using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.Marketplace.Domain;

public sealed class QuoteRequest
{
    private readonly List<string> requestedProviderIds = [];
    private readonly List<string> requestedProviderUserIds = [];
    private readonly List<string> attachmentStorageKeys = [];

    private QuoteRequest(
        string id,
        string customerId,
        string customerUserId,
        string categoryId,
        string? offeringId,
        string coverageZoneCode,
        UtcDateTimeRange preferredServiceWindow,
        string description,
        QuoteRequestUrgency urgency,
        decimal? budgetMin,
        decimal? budgetMax,
        string currency,
        QuoteRequestStatus status,
        string idempotencyKey,
        IEnumerable<string> requestedProviderIds,
        IEnumerable<string> requestedProviderUserIds,
        IEnumerable<string> attachmentStorageKeys,
        DateTime submittedUtc,
        DateTime updatedUtc,
        DateTime? expiresAtUtc,
        DateTime? closedUtc,
        string? acceptedQuoteId)
    {
        Id = id;
        CustomerId = customerId;
        CustomerUserId = customerUserId;
        CategoryId = categoryId;
        OfferingId = offeringId;
        CoverageZoneCode = coverageZoneCode;
        PreferredServiceWindow = preferredServiceWindow;
        Description = description;
        Urgency = urgency;
        BudgetMin = budgetMin;
        BudgetMax = budgetMax;
        Currency = currency;
        Status = status;
        IdempotencyKey = idempotencyKey;
        this.requestedProviderIds.AddRange(requestedProviderIds);
        this.requestedProviderUserIds.AddRange(requestedProviderUserIds);
        this.attachmentStorageKeys.AddRange(attachmentStorageKeys);
        SubmittedUtc = submittedUtc;
        UpdatedUtc = updatedUtc;
        ExpiresAtUtc = expiresAtUtc;
        ClosedUtc = closedUtc;
        AcceptedQuoteId = acceptedQuoteId;
    }

    public string Id { get; }
    public string CustomerId { get; }
    public string CustomerUserId { get; }
    public string CategoryId { get; }
    public string? OfferingId { get; }
    public string CoverageZoneCode { get; }
    public UtcDateTimeRange PreferredServiceWindow { get; }
    public string Description { get; }
    public QuoteRequestUrgency Urgency { get; }
    public decimal? BudgetMin { get; }
    public decimal? BudgetMax { get; }
    public string Currency { get; }
    public QuoteRequestStatus Status { get; private set; }
    public string IdempotencyKey { get; }
    public IReadOnlyCollection<string> RequestedProviderIds => requestedProviderIds;
    public IReadOnlyCollection<string> RequestedProviderUserIds => requestedProviderUserIds;
    public IReadOnlyCollection<string> AttachmentStorageKeys => attachmentStorageKeys;
    public DateTime SubmittedUtc { get; }
    public DateTime UpdatedUtc { get; private set; }
    public DateTime? ExpiresAtUtc { get; }
    public DateTime? ClosedUtc { get; private set; }
    public string? AcceptedQuoteId { get; private set; }
    public bool IsClosed => Status is QuoteRequestStatus.CustomerAccepted or QuoteRequestStatus.Cancelled or QuoteRequestStatus.Expired;

    public static Result<QuoteRequest> Create(
        string id,
        string customerId,
        string customerUserId,
        string categoryId,
        string? offeringId,
        string coverageZoneCode,
        UtcDateTimeRange preferredServiceWindow,
        string description,
        QuoteRequestUrgency urgency,
        decimal? budgetMin,
        decimal? budgetMax,
        string currency,
        string idempotencyKey,
        IEnumerable<string> requestedProviderIds,
        IEnumerable<string> requestedProviderUserIds,
        IEnumerable<string> attachmentStorageKeys,
        DateTime submittedUtc,
        DateTime? expiresAtUtc)
    {
        var validation = Validate(
            id,
            customerId,
            customerUserId,
            categoryId,
            coverageZoneCode,
            description,
            budgetMin,
            budgetMax,
            currency,
            idempotencyKey,
            requestedProviderIds,
            requestedProviderUserIds,
            submittedUtc,
            expiresAtUtc,
            "submitted");

        if (validation.IsFailure)
        {
            return Result<QuoteRequest>.Failure(validation.Error!);
        }

        return Result<QuoteRequest>.Success(new QuoteRequest(
            id.Trim(),
            customerId.Trim(),
            customerUserId.Trim(),
            categoryId.Trim(),
            NormalizeOptional(offeringId),
            NormalizeZoneCode(coverageZoneCode),
            preferredServiceWindow,
            description.Trim(),
            urgency,
            budgetMin,
            budgetMax,
            NormalizeCurrency(currency),
            QuoteRequestStatus.Submitted,
            idempotencyKey.Trim(),
            NormalizeDistinct(requestedProviderIds),
            NormalizeDistinct(requestedProviderUserIds),
            NormalizeDistinct(attachmentStorageKeys),
            submittedUtc,
            submittedUtc,
            expiresAtUtc,
            null,
            null));
    }

    public static Result<QuoteRequest> Rehydrate(
        string id,
        string customerId,
        string customerUserId,
        string categoryId,
        string? offeringId,
        string coverageZoneCode,
        UtcDateTimeRange preferredServiceWindow,
        string description,
        QuoteRequestUrgency urgency,
        decimal? budgetMin,
        decimal? budgetMax,
        string currency,
        QuoteRequestStatus status,
        string idempotencyKey,
        IEnumerable<string> requestedProviderIds,
        IEnumerable<string> requestedProviderUserIds,
        IEnumerable<string> attachmentStorageKeys,
        DateTime submittedUtc,
        DateTime updatedUtc,
        DateTime? expiresAtUtc,
        DateTime? closedUtc,
        string? acceptedQuoteId)
    {
        var validation = Validate(
            id,
            customerId,
            customerUserId,
            categoryId,
            coverageZoneCode,
            description,
            budgetMin,
            budgetMax,
            currency,
            idempotencyKey,
            requestedProviderIds,
            requestedProviderUserIds,
            submittedUtc,
            expiresAtUtc,
            "submitted");

        if (validation.IsFailure)
        {
            return Result<QuoteRequest>.Failure(validation.Error!);
        }

        if (updatedUtc.Kind != DateTimeKind.Utc || (closedUtc.HasValue && closedUtc.Value.Kind != DateTimeKind.Utc))
        {
            return Result<QuoteRequest>.Failure(new Error("marketplace.quote_request.updated_utc_required", "Quote request timestamps must use UTC."));
        }

        if (status == QuoteRequestStatus.CustomerAccepted && string.IsNullOrWhiteSpace(acceptedQuoteId))
        {
            return Result<QuoteRequest>.Failure(new Error("marketplace.quote_request.accepted_quote_required", "Accepted quote requests must track the accepted quote."));
        }

        return Result<QuoteRequest>.Success(new QuoteRequest(
            id.Trim(),
            customerId.Trim(),
            customerUserId.Trim(),
            categoryId.Trim(),
            NormalizeOptional(offeringId),
            NormalizeZoneCode(coverageZoneCode),
            preferredServiceWindow,
            description.Trim(),
            urgency,
            budgetMin,
            budgetMax,
            NormalizeCurrency(currency),
            status,
            idempotencyKey.Trim(),
            NormalizeDistinct(requestedProviderIds),
            NormalizeDistinct(requestedProviderUserIds),
            NormalizeDistinct(attachmentStorageKeys),
            submittedUtc,
            updatedUtc,
            expiresAtUtc,
            closedUtc,
            NormalizeOptional(acceptedQuoteId)));
    }

    public Result MarkProviderResponded(DateTime respondedUtc)
    {
        if (respondedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("marketplace.quote_request.response_utc_required", "Quote request response timestamps must use UTC."));
        }

        if (Status is QuoteRequestStatus.Cancelled or QuoteRequestStatus.CustomerAccepted or QuoteRequestStatus.Expired)
        {
            return Result.Failure(new Error("marketplace.quote_request.closed", "Closed quote requests cannot accept provider responses."));
        }

        Status = QuoteRequestStatus.ProviderResponded;
        UpdatedUtc = respondedUtc;
        return Result.Success();
    }

    public Result AcceptQuote(string quoteId, DateTime acceptedUtc)
    {
        if (acceptedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("marketplace.quote_request.accept_utc_required", "Quote request acceptance must use UTC."));
        }

        if (string.IsNullOrWhiteSpace(quoteId))
        {
            return Result.Failure(new Error("marketplace.quote_request.accepted_quote_required", "An accepted quote id is required."));
        }

        if (Status is QuoteRequestStatus.Cancelled or QuoteRequestStatus.CustomerAccepted or QuoteRequestStatus.Expired)
        {
            return Result.Failure(new Error("marketplace.quote_request.closed", "Closed quote requests cannot accept quotes."));
        }

        AcceptedQuoteId = quoteId.Trim();
        Status = QuoteRequestStatus.CustomerAccepted;
        ClosedUtc = acceptedUtc;
        UpdatedUtc = acceptedUtc;
        return Result.Success();
    }

    public Result Cancel(DateTime cancelledUtc)
    {
        if (cancelledUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("marketplace.quote_request.cancel_utc_required", "Quote request cancellation must use UTC."));
        }

        if (Status == QuoteRequestStatus.CustomerAccepted)
        {
            return Result.Failure(new Error("marketplace.quote_request.accepted", "Accepted quote requests cannot be cancelled."));
        }

        if (Status == QuoteRequestStatus.Cancelled)
        {
            return Result.Failure(new Error("marketplace.quote_request.cancelled", "The quote request is already cancelled."));
        }

        Status = QuoteRequestStatus.Cancelled;
        ClosedUtc = cancelledUtc;
        UpdatedUtc = cancelledUtc;
        return Result.Success();
    }

    public Result Expire(DateTime expiredUtc)
    {
        if (expiredUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("marketplace.quote_request.expire_utc_required", "Quote request expiration must use UTC."));
        }

        if (Status is QuoteRequestStatus.CustomerAccepted or QuoteRequestStatus.Cancelled)
        {
            return Result.Failure(new Error("marketplace.quote_request.closed", "Closed quote requests cannot expire."));
        }

        Status = QuoteRequestStatus.Expired;
        ClosedUtc = expiredUtc;
        UpdatedUtc = expiredUtc;
        return Result.Success();
    }

    public bool IsAvailableForProviderResponses(DateTime utcNow)
        => !ShouldExpireAt(utcNow) && Status is QuoteRequestStatus.Submitted or QuoteRequestStatus.ProviderResponded;

    public bool ShouldExpireAt(DateTime utcNow)
        => ExpiresAtUtc.HasValue
           && utcNow.Kind == DateTimeKind.Utc
           && utcNow >= ExpiresAtUtc.Value
           && Status is QuoteRequestStatus.Submitted or QuoteRequestStatus.ProviderResponded;

    private static Result Validate(
        string id,
        string customerId,
        string customerUserId,
        string categoryId,
        string coverageZoneCode,
        string description,
        decimal? budgetMin,
        decimal? budgetMax,
        string currency,
        string idempotencyKey,
        IEnumerable<string> requestedProviderIds,
        IEnumerable<string> requestedProviderUserIds,
        DateTime submittedUtc,
        DateTime? expiresAtUtc,
        string operation)
    {
        if (string.IsNullOrWhiteSpace(id)
            || string.IsNullOrWhiteSpace(customerId)
            || string.IsNullOrWhiteSpace(customerUserId)
            || string.IsNullOrWhiteSpace(categoryId)
            || string.IsNullOrWhiteSpace(coverageZoneCode)
            || string.IsNullOrWhiteSpace(idempotencyKey))
        {
            return Result.Failure(new Error("marketplace.quote_request.required", "Quote request metadata is incomplete."));
        }

        if (submittedUtc.Kind != DateTimeKind.Utc || (expiresAtUtc.HasValue && expiresAtUtc.Value.Kind != DateTimeKind.Utc))
        {
            return Result.Failure(new Error($"marketplace.quote_request.{operation}_utc_required", "Quote request timestamps must use UTC."));
        }

        if (expiresAtUtc.HasValue && expiresAtUtc.Value <= submittedUtc)
        {
            return Result.Failure(new Error("marketplace.quote_request.expiration_invalid", "Quote request expiration must be after submission."));
        }

        if (string.IsNullOrWhiteSpace(description) || description.Trim().Length < 24)
        {
            return Result.Failure(new Error("marketplace.quote_request.description_invalid", "Quote requests must include enough detail for providers to scope the work."));
        }

        if (budgetMin.HasValue && budgetMin.Value < 0m || budgetMax.HasValue && budgetMax.Value < 0m)
        {
            return Result.Failure(new Error("marketplace.quote_request.budget_invalid", "Budget values cannot be negative."));
        }

        if (budgetMin.HasValue && budgetMax.HasValue && budgetMin.Value > budgetMax.Value)
        {
            return Result.Failure(new Error("marketplace.quote_request.budget_invalid", "Budget minimum cannot exceed budget maximum."));
        }

        if (string.IsNullOrWhiteSpace(currency) || currency.Trim().Length != 3)
        {
            return Result.Failure(new Error("marketplace.quote_request.currency_invalid", "A three-letter currency code is required."));
        }

        var providerIds = NormalizeDistinct(requestedProviderIds);
        var providerUserIds = NormalizeDistinct(requestedProviderUserIds);
        if (providerIds.Count == 0 || providerIds.Count != providerUserIds.Count)
        {
            return Result.Failure(new Error("marketplace.quote_request.providers_required", "Quote requests must target at least one eligible provider."));
        }

        return Result.Success();
    }

    private static string NormalizeCurrency(string currency) => currency.Trim().ToUpperInvariant();
    private static string NormalizeZoneCode(string zoneCode) => zoneCode.Trim().ToUpperInvariant();
    private static string? NormalizeOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static IReadOnlyList<string> NormalizeDistinct(IEnumerable<string> values)
        => values
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(value => value, StringComparer.OrdinalIgnoreCase)
            .ToArray();
}

public sealed class Quote
{
    private Quote(
        string id,
        string quoteRequestId,
        string providerId,
        string providerUserId,
        string customerId,
        string customerUserId,
        Money priceEstimate,
        UtcDateTimeRange timelineEstimate,
        string notes,
        bool visitRequired,
        QuoteStatus status,
        string idempotencyKey,
        DateTime submittedUtc,
        DateTime updatedUtc,
        DateTime? acceptedUtc,
        DateTime? rejectedUtc)
    {
        Id = id;
        QuoteRequestId = quoteRequestId;
        ProviderId = providerId;
        ProviderUserId = providerUserId;
        CustomerId = customerId;
        CustomerUserId = customerUserId;
        PriceEstimate = priceEstimate;
        TimelineEstimate = timelineEstimate;
        Notes = notes;
        VisitRequired = visitRequired;
        Status = status;
        IdempotencyKey = idempotencyKey;
        SubmittedUtc = submittedUtc;
        UpdatedUtc = updatedUtc;
        AcceptedUtc = acceptedUtc;
        RejectedUtc = rejectedUtc;
    }

    public string Id { get; }
    public string QuoteRequestId { get; }
    public string ProviderId { get; }
    public string ProviderUserId { get; }
    public string CustomerId { get; }
    public string CustomerUserId { get; }
    public Money PriceEstimate { get; }
    public UtcDateTimeRange TimelineEstimate { get; }
    public string Notes { get; }
    public bool VisitRequired { get; }
    public QuoteStatus Status { get; private set; }
    public string IdempotencyKey { get; }
    public DateTime SubmittedUtc { get; }
    public DateTime UpdatedUtc { get; private set; }
    public DateTime? AcceptedUtc { get; private set; }
    public DateTime? RejectedUtc { get; private set; }
    public bool IsPending => Status == QuoteStatus.Submitted;

    public static Result<Quote> Create(
        string id,
        string quoteRequestId,
        string providerId,
        string providerUserId,
        string customerId,
        string customerUserId,
        Money priceEstimate,
        UtcDateTimeRange timelineEstimate,
        string? notes,
        bool visitRequired,
        string idempotencyKey,
        DateTime submittedUtc)
    {
        var validation = Validate(
            id,
            quoteRequestId,
            providerId,
            providerUserId,
            customerId,
            customerUserId,
            priceEstimate,
            idempotencyKey,
            submittedUtc,
            "submitted");

        if (validation.IsFailure)
        {
            return Result<Quote>.Failure(validation.Error!);
        }

        return Result<Quote>.Success(new Quote(
            id.Trim(),
            quoteRequestId.Trim(),
            providerId.Trim(),
            providerUserId.Trim(),
            customerId.Trim(),
            customerUserId.Trim(),
            priceEstimate,
            timelineEstimate,
            NormalizeNotes(notes),
            visitRequired,
            QuoteStatus.Submitted,
            idempotencyKey.Trim(),
            submittedUtc,
            submittedUtc,
            null,
            null));
    }

    public static Result<Quote> Rehydrate(
        string id,
        string quoteRequestId,
        string providerId,
        string providerUserId,
        string customerId,
        string customerUserId,
        Money priceEstimate,
        UtcDateTimeRange timelineEstimate,
        string? notes,
        bool visitRequired,
        QuoteStatus status,
        string idempotencyKey,
        DateTime submittedUtc,
        DateTime updatedUtc,
        DateTime? acceptedUtc,
        DateTime? rejectedUtc)
    {
        var validation = Validate(
            id,
            quoteRequestId,
            providerId,
            providerUserId,
            customerId,
            customerUserId,
            priceEstimate,
            idempotencyKey,
            submittedUtc,
            "submitted");

        if (validation.IsFailure)
        {
            return Result<Quote>.Failure(validation.Error!);
        }

        if (updatedUtc.Kind != DateTimeKind.Utc
            || (acceptedUtc.HasValue && acceptedUtc.Value.Kind != DateTimeKind.Utc)
            || (rejectedUtc.HasValue && rejectedUtc.Value.Kind != DateTimeKind.Utc))
        {
            return Result<Quote>.Failure(new Error("marketplace.quote.updated_utc_required", "Quote timestamps must use UTC."));
        }

        return Result<Quote>.Success(new Quote(
            id.Trim(),
            quoteRequestId.Trim(),
            providerId.Trim(),
            providerUserId.Trim(),
            customerId.Trim(),
            customerUserId.Trim(),
            priceEstimate,
            timelineEstimate,
            NormalizeNotes(notes),
            visitRequired,
            status,
            idempotencyKey.Trim(),
            submittedUtc,
            updatedUtc,
            acceptedUtc,
            rejectedUtc));
    }

    public Result Accept(DateTime acceptedUtc)
    {
        if (acceptedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("marketplace.quote.accept_utc_required", "Quote acceptance must use UTC."));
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

    public Result Reject(DateTime rejectedUtc)
    {
        if (rejectedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("marketplace.quote.reject_utc_required", "Quote rejection must use UTC."));
        }

        if (Status != QuoteStatus.Submitted)
        {
            return Result.Failure(new Error("marketplace.quote.invalid_state", "Only submitted quotes can be rejected."));
        }

        Status = QuoteStatus.Rejected;
        RejectedUtc = rejectedUtc;
        UpdatedUtc = rejectedUtc;
        return Result.Success();
    }

    public Result Expire(DateTime expiredUtc)
    {
        if (expiredUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("marketplace.quote.expire_utc_required", "Quote expiration must use UTC."));
        }

        if (Status != QuoteStatus.Submitted)
        {
            return Result.Failure(new Error("marketplace.quote.invalid_state", "Only submitted quotes can expire."));
        }

        Status = QuoteStatus.Expired;
        UpdatedUtc = expiredUtc;
        return Result.Success();
    }

    private static Result Validate(
        string id,
        string quoteRequestId,
        string providerId,
        string providerUserId,
        string customerId,
        string customerUserId,
        Money priceEstimate,
        string idempotencyKey,
        DateTime submittedUtc,
        string operation)
    {
        if (string.IsNullOrWhiteSpace(id)
            || string.IsNullOrWhiteSpace(quoteRequestId)
            || string.IsNullOrWhiteSpace(providerId)
            || string.IsNullOrWhiteSpace(providerUserId)
            || string.IsNullOrWhiteSpace(customerId)
            || string.IsNullOrWhiteSpace(customerUserId)
            || string.IsNullOrWhiteSpace(idempotencyKey))
        {
            return Result.Failure(new Error("marketplace.quote.required", "Quote metadata is incomplete."));
        }

        if (submittedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error($"marketplace.quote.{operation}_utc_required", "Quote timestamps must use UTC."));
        }

        if (priceEstimate.Amount <= 0m)
        {
            return Result.Failure(new Error("marketplace.quote.price_invalid", "Quote price estimates must be greater than zero."));
        }

        return Result.Success();
    }

    private static string NormalizeNotes(string? notes) => string.IsNullOrWhiteSpace(notes) ? string.Empty : notes.Trim();
}

public sealed class QuoteAcceptance
{
    private QuoteAcceptance(
        string id,
        string quoteRequestId,
        string quoteId,
        string customerId,
        string bookingId,
        string idempotencyKey,
        DateTime createdUtc)
    {
        Id = id;
        QuoteRequestId = quoteRequestId;
        CustomerId = customerId;
        QuoteId = quoteId;
        BookingId = bookingId;
        IdempotencyKey = idempotencyKey;
        CreatedUtc = createdUtc;
    }

    public string Id { get; }
    public string QuoteRequestId { get; }
    public string CustomerId { get; }
    public string QuoteId { get; }
    public string BookingId { get; }
    public string IdempotencyKey { get; }
    public DateTime CreatedUtc { get; }

    public static Result<QuoteAcceptance> Create(
        string id,
        string quoteRequestId,
        string quoteId,
        string customerId,
        string bookingId,
        string idempotencyKey,
        DateTime createdUtc)
    {
        if (new[] { id, quoteRequestId, quoteId, customerId, bookingId, idempotencyKey }.Any(string.IsNullOrWhiteSpace))
        {
            return Result<QuoteAcceptance>.Failure(new Error("marketplace.quote_acceptance.required", "Quote acceptance metadata is incomplete."));
        }

        if (createdUtc.Kind != DateTimeKind.Utc)
        {
            return Result<QuoteAcceptance>.Failure(new Error("marketplace.quote_acceptance.created_utc_required", "Quote acceptance timestamps must use UTC."));
        }

        return Result<QuoteAcceptance>.Success(new QuoteAcceptance(
            id.Trim(),
            quoteRequestId.Trim(),
            quoteId.Trim(),
            customerId.Trim(),
            bookingId.Trim(),
            idempotencyKey.Trim(),
            createdUtc));
    }

    public static Result<QuoteAcceptance> Rehydrate(
        string id,
        string quoteRequestId,
        string quoteId,
        string customerId,
        string bookingId,
        string idempotencyKey,
        DateTime createdUtc)
    {
        if (new[] { id, quoteRequestId, quoteId, customerId, bookingId, idempotencyKey }.Any(string.IsNullOrWhiteSpace))
        {
            return Result<QuoteAcceptance>.Failure(new Error("marketplace.quote_acceptance.required", "Quote acceptance metadata is incomplete."));
        }

        if (createdUtc.Kind != DateTimeKind.Utc)
        {
            return Result<QuoteAcceptance>.Failure(new Error("marketplace.quote_acceptance.created_utc_required", "Quote acceptance timestamps must use UTC."));
        }

        return Result<QuoteAcceptance>.Success(new QuoteAcceptance(
            id.Trim(),
            quoteRequestId.Trim(),
            quoteId.Trim(),
            customerId.Trim(),
            bookingId.Trim(),
            idempotencyKey.Trim(),
            createdUtc));
    }
}

public sealed class Booking
{
    private Booking(
        string id,
        string quoteId,
        string quoteRequestId,
        string customerId,
        string providerId,
        UtcDateTimeRange scheduledWindow,
        BookingStatus status,
        DateTime createdUtc,
        string? idempotencyKey)
    {
        Id = id;
        QuoteId = quoteId;
        QuoteRequestId = quoteRequestId;
        CustomerId = customerId;
        ProviderId = providerId;
        ScheduledWindow = scheduledWindow;
        Status = status;
        CreatedUtc = createdUtc;
        IdempotencyKey = idempotencyKey;
    }

    public string Id { get; }
    public string QuoteId { get; }
    public string QuoteRequestId { get; }
    public string CustomerId { get; }
    public string ProviderId { get; }
    public UtcDateTimeRange ScheduledWindow { get; }
    public BookingStatus Status { get; }
    public DateTime CreatedUtc { get; }
    public string? IdempotencyKey { get; }

    public static Result<Booking> Create(
        string id,
        string quoteId,
        string quoteRequestId,
        string customerId,
        string providerId,
        UtcDateTimeRange scheduledWindow,
        string? idempotencyKey,
        DateTime createdUtc)
    {
        if (new[] { id, quoteId, quoteRequestId, customerId, providerId }.Any(string.IsNullOrWhiteSpace))
        {
            return Result<Booking>.Failure(new Error("marketplace.booking.required", "Booking metadata is incomplete."));
        }

        if (createdUtc.Kind != DateTimeKind.Utc)
        {
            return Result<Booking>.Failure(new Error("marketplace.booking.created_utc_required", "Booking timestamps must use UTC."));
        }

        return Result<Booking>.Success(new Booking(
            id.Trim(),
            quoteId.Trim(),
            quoteRequestId.Trim(),
            customerId.Trim(),
            providerId.Trim(),
            scheduledWindow,
            BookingStatus.PendingConfirmation,
            createdUtc,
            string.IsNullOrWhiteSpace(idempotencyKey) ? null : idempotencyKey.Trim()));
    }

    public static Result<Booking> Rehydrate(
        string id,
        string quoteId,
        string quoteRequestId,
        string customerId,
        string providerId,
        UtcDateTimeRange scheduledWindow,
        BookingStatus status,
        DateTime createdUtc,
        string? idempotencyKey)
    {
        if (new[] { id, quoteId, quoteRequestId, customerId, providerId }.Any(string.IsNullOrWhiteSpace))
        {
            return Result<Booking>.Failure(new Error("marketplace.booking.required", "Booking metadata is incomplete."));
        }

        if (createdUtc.Kind != DateTimeKind.Utc)
        {
            return Result<Booking>.Failure(new Error("marketplace.booking.created_utc_required", "Booking timestamps must use UTC."));
        }

        if (status != BookingStatus.PendingConfirmation)
        {
            return Result<Booking>.Failure(new Error("marketplace.booking.status_invalid", "Stage 06 bookings must remain pending confirmation only."));
        }

        return Result<Booking>.Success(new Booking(
            id.Trim(),
            quoteId.Trim(),
            quoteRequestId.Trim(),
            customerId.Trim(),
            providerId.Trim(),
            scheduledWindow,
            BookingStatus.PendingConfirmation,
            createdUtc,
            string.IsNullOrWhiteSpace(idempotencyKey) ? null : idempotencyKey.Trim()));
    }
}

public enum QuoteRequestUrgency
{
    Standard = 1,
    Soon = 2,
    Urgent = 3
}

public enum QuoteRequestStatus
{
    Submitted = 1,
    ProviderResponded = 2,
    CustomerAccepted = 3,
    Cancelled = 4,
    Expired = 5
}

public enum QuoteStatus
{
    Submitted = 1,
    Accepted = 2,
    Rejected = 3,
    Expired = 4
}

public enum BookingStatus
{
    PendingConfirmation = 1
}
