using ServiceMarketplace.SharedKernel.Primitives;
using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.Booking.Domain;

public sealed class Booking
{
    private readonly List<BookingStatusHistoryEntry> statusHistory = [];
    private readonly List<string> completionEvidenceStorageKeys = [];

    private Booking(
        string id,
        BookingSource source,
        string? quoteId,
        string? quoteRequestId,
        string? offeringId,
        string categoryId,
        string serviceTitle,
        string customerId,
        string customerUserId,
        string providerId,
        string providerUserId,
        string providerPublicSlug,
        string providerDisplayName,
        string coverageZoneCode,
        UtcDateTimeRange scheduledWindow,
        BookingAddressSnapshot? serviceAddress,
        BookingPriceSnapshot priceSnapshot,
        bool visitRequired,
        string customerNotes,
        string providerNotes,
        BookingStatus status,
        IEnumerable<BookingStatusHistoryEntry> statusHistory,
        BookingRescheduleProposal? activeRescheduleProposal,
        IEnumerable<string> completionEvidenceStorageKeys,
        string? completionSummary,
        string? cancellationReason,
        DateTime createdUtc,
        DateTime updatedUtc,
        DateTime? confirmedUtc,
        DateTime? startedUtc,
        DateTime? completedUtc,
        DateTime? cancelledUtc,
        string? idempotencyKey)
    {
        Id = id;
        Source = source;
        QuoteId = quoteId;
        QuoteRequestId = quoteRequestId;
        OfferingId = offeringId;
        CategoryId = categoryId;
        ServiceTitle = serviceTitle;
        CustomerId = customerId;
        CustomerUserId = customerUserId;
        ProviderId = providerId;
        ProviderUserId = providerUserId;
        ProviderPublicSlug = providerPublicSlug;
        ProviderDisplayName = providerDisplayName;
        CoverageZoneCode = coverageZoneCode;
        ScheduledWindow = scheduledWindow;
        ServiceAddress = serviceAddress;
        PriceSnapshot = priceSnapshot;
        VisitRequired = visitRequired;
        CustomerNotes = customerNotes;
        ProviderNotes = providerNotes;
        Status = status;
        this.statusHistory.AddRange(statusHistory);
        ActiveRescheduleProposal = activeRescheduleProposal;
        this.completionEvidenceStorageKeys.AddRange(NormalizeDistinct(completionEvidenceStorageKeys));
        CompletionSummary = completionSummary;
        CancellationReason = cancellationReason;
        CreatedUtc = createdUtc;
        UpdatedUtc = updatedUtc;
        ConfirmedUtc = confirmedUtc;
        StartedUtc = startedUtc;
        CompletedUtc = completedUtc;
        CancelledUtc = cancelledUtc;
        IdempotencyKey = idempotencyKey;
    }

    public string Id { get; }
    public BookingSource Source { get; }
    public string? QuoteId { get; }
    public string? QuoteRequestId { get; }
    public string? OfferingId { get; }
    public string CategoryId { get; }
    public string ServiceTitle { get; }
    public string CustomerId { get; }
    public string CustomerUserId { get; }
    public string ProviderId { get; }
    public string ProviderUserId { get; }
    public string ProviderPublicSlug { get; }
    public string ProviderDisplayName { get; }
    public string CoverageZoneCode { get; }
    public UtcDateTimeRange ScheduledWindow { get; private set; }
    public BookingAddressSnapshot? ServiceAddress { get; private set; }
    public BookingPriceSnapshot PriceSnapshot { get; }
    public bool VisitRequired { get; }
    public string CustomerNotes { get; private set; }
    public string ProviderNotes { get; private set; }
    public BookingStatus Status { get; private set; }
    public IReadOnlyCollection<BookingStatusHistoryEntry> StatusHistory => statusHistory;
    public BookingRescheduleProposal? ActiveRescheduleProposal { get; private set; }
    public IReadOnlyCollection<string> CompletionEvidenceStorageKeys => completionEvidenceStorageKeys;
    public string? CompletionSummary { get; private set; }
    public string? CancellationReason { get; private set; }
    public DateTime CreatedUtc { get; }
    public DateTime UpdatedUtc { get; private set; }
    public DateTime? ConfirmedUtc { get; private set; }
    public DateTime? StartedUtc { get; private set; }
    public DateTime? CompletedUtc { get; private set; }
    public DateTime? CancelledUtc { get; private set; }
    public string? IdempotencyKey { get; }

    public static Result<Booking> CreateFromAcceptedQuote(
        string id,
        string quoteId,
        string quoteRequestId,
        string? offeringId,
        string categoryId,
        string serviceTitle,
        string customerId,
        string customerUserId,
        string providerId,
        string providerUserId,
        string providerPublicSlug,
        string providerDisplayName,
        string coverageZoneCode,
        UtcDateTimeRange scheduledWindow,
        BookingPriceSnapshot priceSnapshot,
        bool visitRequired,
        string? customerNotes,
        string? providerNotes,
        string? idempotencyKey,
        DateTime createdUtc)
        => CreateInternal(
            id,
            BookingSource.AcceptedQuote,
            quoteId,
            quoteRequestId,
            offeringId,
            categoryId,
            serviceTitle,
            customerId,
            customerUserId,
            providerId,
            providerUserId,
            providerPublicSlug,
            providerDisplayName,
            coverageZoneCode,
            scheduledWindow,
            null,
            priceSnapshot,
            visitRequired,
            customerNotes,
            providerNotes,
            BookingStatus.PendingCustomerConfirmation,
            idempotencyKey,
            createdUtc);

    public static Result<Booking> CreateInstantBooking(
        string id,
        string offeringId,
        string categoryId,
        string serviceTitle,
        string customerId,
        string customerUserId,
        string providerId,
        string providerUserId,
        string providerPublicSlug,
        string providerDisplayName,
        string coverageZoneCode,
        UtcDateTimeRange scheduledWindow,
        BookingAddressSnapshot serviceAddress,
        BookingPriceSnapshot priceSnapshot,
        string? customerNotes,
        string? idempotencyKey,
        DateTime createdUtc)
        => CreateInternal(
            id,
            BookingSource.InstantBooking,
            null,
            null,
            offeringId,
            categoryId,
            serviceTitle,
            customerId,
            customerUserId,
            providerId,
            providerUserId,
            providerPublicSlug,
            providerDisplayName,
            coverageZoneCode,
            scheduledWindow,
            serviceAddress,
            priceSnapshot,
            false,
            customerNotes,
            null,
            BookingStatus.AwaitingProviderConfirmation,
            idempotencyKey,
            createdUtc);

    public static Result<Booking> CreateGeneratedVisit(
        string id,
        string offeringId,
        string categoryId,
        string serviceTitle,
        string customerId,
        string customerUserId,
        string providerId,
        string providerUserId,
        string providerPublicSlug,
        string providerDisplayName,
        string coverageZoneCode,
        UtcDateTimeRange scheduledWindow,
        BookingAddressSnapshot serviceAddress,
        BookingPriceSnapshot priceSnapshot,
        string? customerNotes,
        string? idempotencyKey,
        DateTime createdUtc)
        => CreateInternal(
            id,
            BookingSource.GeneratedVisit,
            null,
            null,
            offeringId,
            categoryId,
            serviceTitle,
            customerId,
            customerUserId,
            providerId,
            providerUserId,
            providerPublicSlug,
            providerDisplayName,
            coverageZoneCode,
            scheduledWindow,
            serviceAddress,
            priceSnapshot,
            false,
            customerNotes,
            null,
            BookingStatus.AwaitingProviderConfirmation,
            idempotencyKey,
            createdUtc);

    public static Result<Booking> Rehydrate(
        string id,
        BookingSource source,
        string? quoteId,
        string? quoteRequestId,
        string? offeringId,
        string categoryId,
        string serviceTitle,
        string customerId,
        string customerUserId,
        string providerId,
        string providerUserId,
        string providerPublicSlug,
        string providerDisplayName,
        string coverageZoneCode,
        UtcDateTimeRange scheduledWindow,
        BookingAddressSnapshot? serviceAddress,
        BookingPriceSnapshot priceSnapshot,
        bool visitRequired,
        string? customerNotes,
        string? providerNotes,
        BookingStatus status,
        IEnumerable<BookingStatusHistoryEntry> statusHistory,
        BookingRescheduleProposal? activeRescheduleProposal,
        IEnumerable<string> completionEvidenceStorageKeys,
        string? completionSummary,
        string? cancellationReason,
        DateTime createdUtc,
        DateTime updatedUtc,
        DateTime? confirmedUtc,
        DateTime? startedUtc,
        DateTime? completedUtc,
        DateTime? cancelledUtc,
        string? idempotencyKey)
    {
        var validation = Validate(
            id,
            source,
            quoteId,
            quoteRequestId,
            offeringId,
            categoryId,
            serviceTitle,
            customerId,
            customerUserId,
            providerId,
            providerUserId,
            providerPublicSlug,
            providerDisplayName,
            coverageZoneCode,
            priceSnapshot,
            createdUtc);

        if (validation.IsFailure)
        {
            return Result<Booking>.Failure(validation.Error!);
        }

        if (updatedUtc.Kind != DateTimeKind.Utc
            || (confirmedUtc.HasValue && confirmedUtc.Value.Kind != DateTimeKind.Utc)
            || (startedUtc.HasValue && startedUtc.Value.Kind != DateTimeKind.Utc)
            || (completedUtc.HasValue && completedUtc.Value.Kind != DateTimeKind.Utc)
            || (cancelledUtc.HasValue && cancelledUtc.Value.Kind != DateTimeKind.Utc))
        {
            return Result<Booking>.Failure(new Error("marketplace.booking.updated_utc_required", "Booking timestamps must use UTC."));
        }

        var normalizedHistory = statusHistory.ToArray();
        if (normalizedHistory.Length == 0)
        {
            return Result<Booking>.Failure(new Error("marketplace.booking.history_required", "Bookings must record status history."));
        }

        if (status is BookingStatus.Completed && string.IsNullOrWhiteSpace(completionSummary) && !NormalizeDistinct(completionEvidenceStorageKeys).Any())
        {
            return Result<Booking>.Failure(new Error("marketplace.booking.completion_invalid", "Completed bookings must capture proof or a completion summary."));
        }

        return Result<Booking>.Success(new Booking(
            id.Trim(),
            source,
            NormalizeOptional(quoteId),
            NormalizeOptional(quoteRequestId),
            NormalizeOptional(offeringId),
            categoryId.Trim(),
            serviceTitle.Trim(),
            customerId.Trim(),
            customerUserId.Trim(),
            providerId.Trim(),
            providerUserId.Trim(),
            providerPublicSlug.Trim(),
            providerDisplayName.Trim(),
            NormalizeZoneCode(coverageZoneCode),
            scheduledWindow,
            serviceAddress,
            priceSnapshot,
            visitRequired,
            NormalizeNotes(customerNotes),
            NormalizeNotes(providerNotes),
            status,
            normalizedHistory,
            activeRescheduleProposal,
            completionEvidenceStorageKeys,
            NormalizeOptional(completionSummary),
            NormalizeOptional(cancellationReason),
            createdUtc,
            updatedUtc,
            confirmedUtc,
            startedUtc,
            completedUtc,
            cancelledUtc,
            NormalizeOptional(idempotencyKey)));
    }

    public Result ConfirmByCustomer(BookingAddressSnapshot serviceAddress, string? customerNotes, DateTime confirmedUtc)
    {
        if (confirmedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("marketplace.booking.confirm_utc_required", "Booking confirmation must use UTC."));
        }

        var transition = BookingLifecycleStateMachine.RequireTransition(Status, BookingTransition.CustomerConfirm);
        if (transition.IsFailure)
        {
            return transition;
        }

        ServiceAddress = serviceAddress;
        CustomerNotes = NormalizeNotes(customerNotes);
        UpdatedUtc = confirmedUtc;
        TransitionTo(transition.Value!.NextStatus, BookingActor.Customer, "CustomerConfirmed", "Customer confirmed the booking details.", confirmedUtc);
        return Result.Success();
    }

    public Result AcceptByProvider(string? providerNotes, DateTime acceptedUtc)
    {
        if (acceptedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("marketplace.booking.provider_accept_utc_required", "Provider booking acceptance must use UTC."));
        }

        var transition = BookingLifecycleStateMachine.RequireTransition(Status, BookingTransition.ProviderAccept);
        if (transition.IsFailure)
        {
            return transition;
        }

        ProviderNotes = NormalizeNotes(providerNotes);
        ConfirmedUtc = acceptedUtc;
        UpdatedUtc = acceptedUtc;
        TransitionTo(transition.Value!.NextStatus, BookingActor.Provider, "ProviderAccepted", ProviderNotes, acceptedUtc);
        return Result.Success();
    }

    public Result RejectByProvider(string reason, DateTime rejectedUtc)
    {
        if (rejectedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("marketplace.booking.provider_reject_utc_required", "Provider booking rejection must use UTC."));
        }

        var transition = BookingLifecycleStateMachine.RequireTransition(Status, BookingTransition.ProviderReject);
        if (transition.IsFailure)
        {
            return transition;
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            return Result.Failure(new Error("marketplace.booking.rejection_reason_required", "A rejection reason is required."));
        }

        ActiveRescheduleProposal = null;
        CancellationReason = reason.Trim();
        CancelledUtc = rejectedUtc;
        UpdatedUtc = rejectedUtc;
        TransitionTo(transition.Value!.NextStatus, BookingActor.Provider, "ProviderRejected", CancellationReason, rejectedUtc);
        return Result.Success();
    }

    public Result CancelByCustomer(string reason, DateTime cancelledUtc)
    {
        if (cancelledUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("marketplace.booking.cancel_utc_required", "Booking cancellation must use UTC."));
        }

        var transition = BookingLifecycleStateMachine.RequireTransition(Status, BookingTransition.CustomerCancel);
        if (transition.IsFailure)
        {
            return transition;
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            return Result.Failure(new Error("marketplace.booking.cancellation_reason_required", "A cancellation reason is required."));
        }

        ActiveRescheduleProposal = null;
        CancellationReason = reason.Trim();
        CancelledUtc = cancelledUtc;
        UpdatedUtc = cancelledUtc;
        TransitionTo(transition.Value!.NextStatus, BookingActor.Customer, "CustomerCancelled", CancellationReason, cancelledUtc);
        return Result.Success();
    }

    public Result ProposeReschedule(BookingActor actor, UtcDateTimeRange requestedWindow, string? note, DateTime proposedUtc)
    {
        if (proposedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("marketplace.booking.reschedule_utc_required", "Booking reschedule timestamps must use UTC."));
        }

        var transition = actor switch
        {
            BookingActor.Customer => BookingLifecycleStateMachine.RequireTransition(Status, BookingTransition.CustomerRequestReschedule),
            BookingActor.Provider => BookingLifecycleStateMachine.RequireTransition(Status, BookingTransition.ProviderRequestReschedule),
            _ => Result<BookingLifecycleTransition>.Failure(new Error("marketplace.booking.reschedule_forbidden", "Only customers and providers can request reschedules."))
        };

        if (transition.IsFailure)
        {
            return transition;
        }

        if (requestedWindow.StartsAtUtc == ScheduledWindow.StartsAtUtc && requestedWindow.EndsAtUtc == ScheduledWindow.EndsAtUtc)
        {
            return Result.Failure(new Error("marketplace.booking.reschedule_same_window", "A reschedule request must propose a different time window."));
        }

        ActiveRescheduleProposal = new BookingRescheduleProposal(actor, requestedWindow, NormalizeOptional(note), Status, proposedUtc);
        UpdatedUtc = proposedUtc;
        TransitionTo(transition.Value!.NextStatus, actor, "RescheduleProposed", note, proposedUtc);
        return Result.Success();
    }

    public Result AcceptReschedule(BookingActor actor, DateTime acceptedUtc)
    {
        if (acceptedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("marketplace.booking.reschedule_accept_utc_required", "Booking reschedule acceptance must use UTC."));
        }

        if (ActiveRescheduleProposal is null)
        {
            return Result.Failure(new Error("marketplace.booking.reschedule_missing", "There is no active reschedule request to accept."));
        }

        if (actor == ActiveRescheduleProposal.RequestedBy)
        {
            return Result.Failure(new Error("marketplace.booking.reschedule_forbidden", "The proposing actor cannot accept its own reschedule request."));
        }

        var transition = actor switch
        {
            BookingActor.Customer => BookingLifecycleStateMachine.RequireTransition(Status, BookingTransition.CustomerAcceptReschedule),
            BookingActor.Provider => BookingLifecycleStateMachine.RequireTransition(Status, BookingTransition.ProviderAcceptReschedule),
            _ => Result<BookingLifecycleTransition>.Failure(new Error("marketplace.booking.reschedule_forbidden", "Only customers and providers can accept reschedules."))
        };

        if (transition.IsFailure)
        {
            return transition;
        }

        ScheduledWindow = ActiveRescheduleProposal.RequestedWindow;
        var returnStatus = ActiveRescheduleProposal.ReturnStatus;
        ActiveRescheduleProposal = null;
        UpdatedUtc = acceptedUtc;
        TransitionTo(returnStatus, actor, "RescheduleAccepted", "The requested reschedule window was accepted.", acceptedUtc);
        return Result.Success();
    }

    public Result DeclineReschedule(BookingActor actor, string? note, DateTime declinedUtc)
    {
        if (declinedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("marketplace.booking.reschedule_decline_utc_required", "Booking reschedule decline must use UTC."));
        }

        if (ActiveRescheduleProposal is null)
        {
            return Result.Failure(new Error("marketplace.booking.reschedule_missing", "There is no active reschedule request to decline."));
        }

        if (actor == ActiveRescheduleProposal.RequestedBy)
        {
            return Result.Failure(new Error("marketplace.booking.reschedule_forbidden", "The proposing actor cannot decline its own reschedule request."));
        }

        var transition = actor switch
        {
            BookingActor.Customer => BookingLifecycleStateMachine.RequireTransition(Status, BookingTransition.CustomerDeclineReschedule),
            BookingActor.Provider => BookingLifecycleStateMachine.RequireTransition(Status, BookingTransition.ProviderDeclineReschedule),
            _ => Result<BookingLifecycleTransition>.Failure(new Error("marketplace.booking.reschedule_forbidden", "Only customers and providers can decline reschedules."))
        };

        if (transition.IsFailure)
        {
            return transition;
        }

        var returnStatus = ActiveRescheduleProposal.ReturnStatus;
        ActiveRescheduleProposal = null;
        UpdatedUtc = declinedUtc;
        TransitionTo(returnStatus, actor, "RescheduleDeclined", note, declinedUtc);
        return Result.Success();
    }

    public Result StartWork(DateTime startedUtc)
    {
        if (startedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("marketplace.booking.start_utc_required", "Booking start timestamps must use UTC."));
        }

        var transition = BookingLifecycleStateMachine.RequireTransition(Status, BookingTransition.ProviderStartWork);
        if (transition.IsFailure)
        {
            return transition;
        }

        StartedUtc = startedUtc;
        UpdatedUtc = startedUtc;
        TransitionTo(transition.Value!.NextStatus, BookingActor.Provider, "WorkStarted", "Provider started work.", startedUtc);
        return Result.Success();
    }

    public Result AddCompletionEvidence(IEnumerable<string> storageKeys, DateTime evidenceUtc)
    {
        if (evidenceUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("marketplace.booking.evidence_utc_required", "Booking evidence timestamps must use UTC."));
        }

        if (Status is not BookingStatus.Confirmed and not BookingStatus.InProgress)
        {
            return Result.Failure(new Error("marketplace.booking.invalid_state", "Evidence can only be attached once a booking is confirmed or in progress."));
        }

        var normalizedKeys = NormalizeDistinct(storageKeys);
        if (normalizedKeys.Count == 0)
        {
            return Result.Failure(new Error("marketplace.booking.evidence_required", "At least one evidence storage key is required."));
        }

        foreach (var key in normalizedKeys)
        {
            if (!completionEvidenceStorageKeys.Contains(key, StringComparer.OrdinalIgnoreCase))
            {
                completionEvidenceStorageKeys.Add(key);
            }
        }

        UpdatedUtc = evidenceUtc;
        statusHistory.Add(new BookingStatusHistoryEntry(Status, BookingActor.Provider, "EvidenceAdded", $"Attached {normalizedKeys.Count} proof item(s).", evidenceUtc));
        return Result.Success();
    }

    public Result CompleteWork(string? completionSummary, IEnumerable<string> storageKeys, DateTime completedUtc)
    {
        if (completedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("marketplace.booking.complete_utc_required", "Booking completion must use UTC."));
        }

        var transition = BookingLifecycleStateMachine.RequireTransition(Status, BookingTransition.ProviderCompleteWork);
        if (transition.IsFailure)
        {
            return transition;
        }

        var normalizedKeys = NormalizeDistinct(storageKeys);
        if (string.IsNullOrWhiteSpace(completionSummary) && normalizedKeys.Count == 0 && completionEvidenceStorageKeys.Count == 0)
        {
            return Result.Failure(new Error("marketplace.booking.completion_invalid", "Booking completion requires a summary or proof."));
        }

        foreach (var key in normalizedKeys)
        {
            if (!completionEvidenceStorageKeys.Contains(key, StringComparer.OrdinalIgnoreCase))
            {
                completionEvidenceStorageKeys.Add(key);
            }
        }

        CompletionSummary = NormalizeOptional(completionSummary);
        CompletedUtc = completedUtc;
        UpdatedUtc = completedUtc;
        TransitionTo(transition.Value!.NextStatus, BookingActor.Provider, "WorkCompleted", CompletionSummary, completedUtc);
        return Result.Success();
    }

    public bool Overlaps(UtcDateTimeRange range)
        => Status is not BookingStatus.Cancelled
           && Status is not BookingStatus.Completed
           && ScheduledWindow.Overlaps(range);

    private static Result<Booking> CreateInternal(
        string id,
        BookingSource source,
        string? quoteId,
        string? quoteRequestId,
        string? offeringId,
        string categoryId,
        string serviceTitle,
        string customerId,
        string customerUserId,
        string providerId,
        string providerUserId,
        string providerPublicSlug,
        string providerDisplayName,
        string coverageZoneCode,
        UtcDateTimeRange scheduledWindow,
        BookingAddressSnapshot? serviceAddress,
        BookingPriceSnapshot priceSnapshot,
        bool visitRequired,
        string? customerNotes,
        string? providerNotes,
        BookingStatus initialStatus,
        string? idempotencyKey,
        DateTime createdUtc)
    {
        var validation = Validate(
            id,
            source,
            quoteId,
            quoteRequestId,
            offeringId,
            categoryId,
            serviceTitle,
            customerId,
            customerUserId,
            providerId,
            providerUserId,
            providerPublicSlug,
            providerDisplayName,
            coverageZoneCode,
            priceSnapshot,
            createdUtc);

        if (validation.IsFailure)
        {
            return Result<Booking>.Failure(validation.Error!);
        }

        var historyEntry = new BookingStatusHistoryEntry(initialStatus, BookingActor.System, "Created", $"Booking created from {source}.", createdUtc);
        return Result<Booking>.Success(new Booking(
            id.Trim(),
            source,
            NormalizeOptional(quoteId),
            NormalizeOptional(quoteRequestId),
            NormalizeOptional(offeringId),
            categoryId.Trim(),
            serviceTitle.Trim(),
            customerId.Trim(),
            customerUserId.Trim(),
            providerId.Trim(),
            providerUserId.Trim(),
            providerPublicSlug.Trim(),
            providerDisplayName.Trim(),
            NormalizeZoneCode(coverageZoneCode),
            scheduledWindow,
            serviceAddress,
            priceSnapshot,
            visitRequired,
            NormalizeNotes(customerNotes),
            NormalizeNotes(providerNotes),
            initialStatus,
            [historyEntry],
            null,
            [],
            null,
            null,
            createdUtc,
            createdUtc,
            null,
            null,
            null,
            null,
            NormalizeOptional(idempotencyKey)));
    }

    private void TransitionTo(BookingStatus nextStatus, BookingActor actor, string action, string? note, DateTime changedUtc)
    {
        Status = nextStatus;
        statusHistory.Add(new BookingStatusHistoryEntry(nextStatus, actor, action, NormalizeOptional(note), changedUtc));
    }

    private static Result Validate(
        string id,
        BookingSource source,
        string? quoteId,
        string? quoteRequestId,
        string? offeringId,
        string categoryId,
        string serviceTitle,
        string customerId,
        string customerUserId,
        string providerId,
        string providerUserId,
        string providerPublicSlug,
        string providerDisplayName,
        string coverageZoneCode,
        BookingPriceSnapshot priceSnapshot,
        DateTime createdUtc)
    {
        if (new[]
            {
                id,
                categoryId,
                serviceTitle,
                customerId,
                customerUserId,
                providerId,
                providerUserId,
                providerPublicSlug,
                providerDisplayName,
                coverageZoneCode
            }.Any(string.IsNullOrWhiteSpace))
        {
            return Result.Failure(new Error("marketplace.booking.required", "Booking metadata is incomplete."));
        }

        if (createdUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("marketplace.booking.created_utc_required", "Booking timestamps must use UTC."));
        }

        if (source == BookingSource.AcceptedQuote && (string.IsNullOrWhiteSpace(quoteId) || string.IsNullOrWhiteSpace(quoteRequestId)))
        {
            return Result.Failure(new Error("marketplace.booking.quote_source_invalid", "Accepted-quote bookings must reference the originating quote and quote request."));
        }

        if (source is BookingSource.InstantBooking or BookingSource.GeneratedVisit && string.IsNullOrWhiteSpace(offeringId))
        {
            return Result.Failure(new Error("marketplace.booking.offering_required", "Offering-backed bookings must reference the selected offering."));
        }

        if (priceSnapshot.Total.Amount <= 0m)
        {
            return Result.Failure(new Error("marketplace.booking.price_invalid", "Bookings must capture a positive price snapshot."));
        }

        return Result.Success();
    }

    private static string NormalizeZoneCode(string zoneCode) => zoneCode.Trim().ToUpperInvariant();
    private static string NormalizeNotes(string? notes) => string.IsNullOrWhiteSpace(notes) ? string.Empty : notes.Trim();
    private static string? NormalizeOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static IReadOnlyList<string> NormalizeDistinct(IEnumerable<string> values)
        => values
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(value => value, StringComparer.OrdinalIgnoreCase)
            .ToArray();
}

public sealed record BookingAddressSnapshot(
    string Line1,
    string? Line2,
    string City,
    string Region,
    string PostalCode,
    string CountryCode,
    string AddressType)
{
    public static Result<BookingAddressSnapshot> Create(
        string line1,
        string? line2,
        string city,
        string region,
        string postalCode,
        string countryCode,
        string addressType)
    {
        if (new[] { line1, city, region, postalCode, countryCode, addressType }.Any(string.IsNullOrWhiteSpace))
        {
            return Result<BookingAddressSnapshot>.Failure(new Error("marketplace.booking.address_required", "A complete service address is required."));
        }

        return Result<BookingAddressSnapshot>.Success(new BookingAddressSnapshot(
            line1.Trim(),
            string.IsNullOrWhiteSpace(line2) ? null : line2.Trim(),
            city.Trim(),
            region.Trim(),
            postalCode.Trim(),
            countryCode.Trim().ToUpperInvariant(),
            addressType.Trim()));
    }
}

public sealed record BookingPriceSnapshot(Money Total, string PricingModel)
{
    public static Result<BookingPriceSnapshot> Create(Money total, string pricingModel)
    {
        if (total.Amount <= 0m)
        {
            return Result<BookingPriceSnapshot>.Failure(new Error("marketplace.booking.price_invalid", "Booking price snapshots must be greater than zero."));
        }

        if (string.IsNullOrWhiteSpace(pricingModel))
        {
            return Result<BookingPriceSnapshot>.Failure(new Error("marketplace.booking.pricing_model_required", "A booking pricing model is required."));
        }

        return Result<BookingPriceSnapshot>.Success(new BookingPriceSnapshot(total, pricingModel.Trim()));
    }
}

public sealed record BookingStatusHistoryEntry(
    BookingStatus Status,
    BookingActor Actor,
    string Action,
    string? Note,
    DateTime ChangedUtc);

public sealed record BookingRescheduleProposal(
    BookingActor RequestedBy,
    UtcDateTimeRange RequestedWindow,
    string? Note,
    BookingStatus ReturnStatus,
    DateTime CreatedUtc);

public sealed record BookingActionRecord(
    string Id,
    string BookingId,
    string ActionName,
    string IdempotencyKey,
    string ResultingStatus,
    DateTime CreatedUtc);

public enum BookingSource
{
    AcceptedQuote = 1,
    InstantBooking = 2,
    GeneratedVisit = 3
}

public enum BookingStatus
{
    PendingCustomerConfirmation = 1,
    AwaitingProviderConfirmation = 2,
    Confirmed = 3,
    ReschedulePending = 4,
    InProgress = 5,
    Completed = 6,
    Cancelled = 7
}

public enum BookingActor
{
    System = 1,
    Customer = 2,
    Provider = 3,
    Admin = 4
}

internal static class BookingLifecycleStateMachine
{
    private static readonly IReadOnlyDictionary<BookingTransition, BookingLifecycleTransition> Transitions =
        new Dictionary<BookingTransition, BookingLifecycleTransition>
        {
            [BookingTransition.CustomerConfirm] = new([BookingStatus.PendingCustomerConfirmation], BookingStatus.AwaitingProviderConfirmation, "Only pending customer confirmation bookings can be confirmed by the customer."),
            [BookingTransition.ProviderAccept] = new([BookingStatus.AwaitingProviderConfirmation], BookingStatus.Confirmed, "Only bookings awaiting provider confirmation can be accepted."),
            [BookingTransition.ProviderReject] = new([BookingStatus.AwaitingProviderConfirmation], BookingStatus.Cancelled, "Only bookings awaiting provider confirmation can be rejected."),
            [BookingTransition.CustomerCancel] = new([BookingStatus.PendingCustomerConfirmation, BookingStatus.AwaitingProviderConfirmation, BookingStatus.Confirmed, BookingStatus.ReschedulePending], BookingStatus.Cancelled, "This booking can no longer be cancelled."),
            [BookingTransition.CustomerRequestReschedule] = new([BookingStatus.AwaitingProviderConfirmation, BookingStatus.Confirmed], BookingStatus.ReschedulePending, "Only awaiting or confirmed bookings can be rescheduled."),
            [BookingTransition.ProviderRequestReschedule] = new([BookingStatus.AwaitingProviderConfirmation, BookingStatus.Confirmed], BookingStatus.ReschedulePending, "Only awaiting or confirmed bookings can be rescheduled."),
            [BookingTransition.CustomerAcceptReschedule] = new([BookingStatus.ReschedulePending], BookingStatus.ReschedulePending, "There is no active reschedule request to accept."),
            [BookingTransition.ProviderAcceptReschedule] = new([BookingStatus.ReschedulePending], BookingStatus.ReschedulePending, "There is no active reschedule request to accept."),
            [BookingTransition.CustomerDeclineReschedule] = new([BookingStatus.ReschedulePending], BookingStatus.ReschedulePending, "There is no active reschedule request to decline."),
            [BookingTransition.ProviderDeclineReschedule] = new([BookingStatus.ReschedulePending], BookingStatus.ReschedulePending, "There is no active reschedule request to decline."),
            [BookingTransition.ProviderStartWork] = new([BookingStatus.Confirmed], BookingStatus.InProgress, "Only confirmed bookings can be started."),
            [BookingTransition.ProviderCompleteWork] = new([BookingStatus.InProgress], BookingStatus.Completed, "Only in-progress bookings can be completed.")
        };

    public static Result<BookingLifecycleTransition> RequireTransition(BookingStatus currentStatus, BookingTransition transition)
    {
        var lifecycle = Transitions[transition];
        return lifecycle.AllowedStatuses.Contains(currentStatus)
            ? Result<BookingLifecycleTransition>.Success(lifecycle)
            : Result<BookingLifecycleTransition>.Failure(new Error("marketplace.booking.invalid_state", lifecycle.InvalidStateMessage));
    }
}

internal sealed record BookingLifecycleTransition(
    IReadOnlyCollection<BookingStatus> AllowedStatuses,
    BookingStatus NextStatus,
    string InvalidStateMessage);

internal enum BookingTransition
{
    CustomerConfirm = 1,
    ProviderAccept = 2,
    ProviderReject = 3,
    CustomerCancel = 4,
    CustomerRequestReschedule = 5,
    ProviderRequestReschedule = 6,
    CustomerAcceptReschedule = 7,
    ProviderAcceptReschedule = 8,
    CustomerDeclineReschedule = 9,
    ProviderDeclineReschedule = 10,
    ProviderStartWork = 11,
    ProviderCompleteWork = 12
}
