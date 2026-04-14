using Microsoft.Extensions.Logging;
using ServiceMarketplace.Contracts.Booking;
using ServiceMarketplace.Contracts.Marketplace;
using ServiceMarketplace.Marketplace.Application.Abstractions;
using ServiceMarketplace.Marketplace.Domain;
using ServiceMarketplace.SharedKernel.Primitives;
using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.Marketplace.Application.UseCases;

public sealed record CustomerMarketplaceActor(string UserId, string CustomerProfileId);
public sealed record CreateCustomerQuoteRequestCommand(CustomerMarketplaceActor Customer, CreateQuoteRequestRequest Request);
public sealed record ListCustomerQuoteRequestsQuery(CustomerMarketplaceActor Customer);
public sealed record CancelCustomerQuoteRequestCommand(string QuoteRequestId, CustomerMarketplaceActor Customer);
public sealed record GetCustomerQuoteComparisonQuery(string QuoteRequestId, CustomerMarketplaceActor Customer);
public sealed record AcceptCustomerQuoteCommand(string QuoteRequestId, CustomerMarketplaceActor Customer, AcceptQuoteRequest Request);
public sealed record ListProviderQuoteInboxQuery(ProviderDiscoveryProjection Provider);
public sealed record SubmitProviderQuoteCommand(string QuoteRequestId, ProviderDiscoveryProjection Provider, SubmitProviderQuoteRequest Request);

public sealed class CreateCustomerQuoteRequestHandler(
    IServiceCategoryRepository categoryRepository,
    IServiceOfferingRepository offeringRepository,
    IServiceOfferingSearchRepository searchRepository,
    IQuoteRequestRepository quoteRequestRepository,
    TimeProvider timeProvider,
    ILogger<CreateCustomerQuoteRequestHandler> logger)
{
    public async Task<Result<QuoteRequestSummaryResponse>> HandleAsync(CreateCustomerQuoteRequestCommand command, CancellationToken cancellationToken)
    {
        var existing = await quoteRequestRepository.GetByIdempotencyKeyAsync(command.Request.IdempotencyKey ?? string.Empty, cancellationToken);
        if (existing is not null)
        {
            return Result<QuoteRequestSummaryResponse>.Success(await MarketplaceQuoteHandlerSupport.MapQuoteRequestAsync(existing, categoryRepository, null, null, cancellationToken));
        }

        var category = await categoryRepository.GetByIdAsync(command.Request.CategoryId, cancellationToken);
        if (category is null || !category.IsActive)
        {
            return Result<QuoteRequestSummaryResponse>.Failure(new Error("marketplace.quote_request.category_missing", "The selected active service category could not be found."));
        }

        if (!string.IsNullOrWhiteSpace(command.Request.OfferingId))
        {
            var offering = await offeringRepository.GetByIdAsync(command.Request.OfferingId, cancellationToken);
            if (offering is null || !string.Equals(offering.CategoryId, category.Id, StringComparison.OrdinalIgnoreCase))
            {
                return Result<QuoteRequestSummaryResponse>.Failure(new Error("marketplace.quote_request.offering_invalid", "The selected offering does not belong to the requested category."));
            }
        }

        var routingCandidates = await MarketplaceQuoteHandlerSupport.ResolveRoutingCandidatesAsync(command.Request, category, searchRepository, cancellationToken);
        if (routingCandidates.IsFailure)
        {
            return Result<QuoteRequestSummaryResponse>.Failure(routingCandidates.Error!);
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var expiresAtUtc = utcNow.AddDays(7);
        var urgencyResult = MarketplaceQuoteHandlerSupport.ParseUrgency(command.Request.Urgency);
        if (urgencyResult.IsFailure)
        {
            return Result<QuoteRequestSummaryResponse>.Failure(urgencyResult.Error!);
        }

        var selectedProviders = routingCandidates.Value!;
        var preferredWindowResult = MarketplaceQuoteHandlerSupport.CreateUtcRange(
            command.Request.PreferredStartsAtUtc,
            command.Request.PreferredEndsAtUtc,
            "marketplace.quote_request.window_invalid",
            "The preferred quote window must use UTC timestamps.");
        if (preferredWindowResult.IsFailure)
        {
            return Result<QuoteRequestSummaryResponse>.Failure(preferredWindowResult.Error!);
        }

        var createResult = QuoteRequest.Create(
            Guid.NewGuid().ToString("N"),
            command.Customer.CustomerProfileId,
            command.Customer.UserId,
            category.Id,
            command.Request.OfferingId,
            command.Request.CoverageZoneCode,
            preferredWindowResult.Value!,
            command.Request.Description,
            urgencyResult.Value!,
            command.Request.BudgetMin,
            command.Request.BudgetMax,
            command.Request.Currency,
            command.Request.IdempotencyKey ?? Guid.NewGuid().ToString("N"),
            selectedProviders.Select(candidate => candidate.ProviderId),
            selectedProviders.Select(candidate => candidate.ProviderUserId),
            command.Request.AttachmentStorageKeys,
            utcNow,
            expiresAtUtc);

        if (createResult.IsFailure)
        {
            return Result<QuoteRequestSummaryResponse>.Failure(createResult.Error!);
        }

        await quoteRequestRepository.SaveAsync(createResult.Value!, cancellationToken);
        logger.LogInformation("Created quote request {QuoteRequestId} for customer {CustomerId}.", createResult.Value!.Id, command.Customer.CustomerProfileId);
        return Result<QuoteRequestSummaryResponse>.Success(await MarketplaceQuoteHandlerSupport.MapQuoteRequestAsync(createResult.Value!, categoryRepository, null, null, cancellationToken));
    }
}

public sealed class ListCustomerQuoteRequestsHandler(
    IQuoteRequestRepository quoteRequestRepository,
    IQuoteRepository quoteRepository,
    IAcceptedQuoteBookingLookup bookingLookup,
    IServiceCategoryRepository categoryRepository,
    TimeProvider timeProvider)
{
    public async Task<Result<IReadOnlyList<QuoteRequestSummaryResponse>>> HandleAsync(ListCustomerQuoteRequestsQuery query, CancellationToken cancellationToken)
    {
        var requests = await quoteRequestRepository.ListForCustomerAsync(query.Customer.CustomerProfileId, cancellationToken);
        var results = new List<QuoteRequestSummaryResponse>(requests.Count);

        foreach (var request in requests.OrderByDescending(item => item.SubmittedUtc))
        {
            await MarketplaceQuoteHandlerSupport.ExpireIfNeededAsync(request, quoteRequestRepository, quoteRepository, timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
            results.Add(await MarketplaceQuoteHandlerSupport.MapQuoteRequestAsync(request, categoryRepository, quoteRepository, bookingLookup, cancellationToken));
        }

        return Result<IReadOnlyList<QuoteRequestSummaryResponse>>.Success(results);
    }
}

public sealed class CancelCustomerQuoteRequestHandler(
    IQuoteRequestRepository quoteRequestRepository,
    IQuoteRepository quoteRepository,
    IServiceCategoryRepository categoryRepository,
    TimeProvider timeProvider)
{
    public async Task<Result<QuoteRequestSummaryResponse>> HandleAsync(CancelCustomerQuoteRequestCommand command, CancellationToken cancellationToken)
    {
        var quoteRequest = await quoteRequestRepository.GetByIdAsync(command.QuoteRequestId, cancellationToken);
        if (quoteRequest is null)
        {
            return Result<QuoteRequestSummaryResponse>.Failure(new Error("marketplace.quote_request.missing", "The requested quote request could not be found."));
        }

        var ownerValidation = MarketplaceQuoteHandlerSupport.ValidateCustomerOwnership(command.Customer, quoteRequest);
        if (ownerValidation.IsFailure)
        {
            return Result<QuoteRequestSummaryResponse>.Failure(ownerValidation.Error!);
        }

        await MarketplaceQuoteHandlerSupport.ExpireIfNeededAsync(quoteRequest, quoteRequestRepository, quoteRepository, timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        if (quoteRequest.Status == QuoteRequestStatus.Cancelled)
        {
            return Result<QuoteRequestSummaryResponse>.Success(await MarketplaceQuoteHandlerSupport.MapQuoteRequestAsync(quoteRequest, categoryRepository, quoteRepository, null, cancellationToken));
        }

        var cancelResult = quoteRequest.Cancel(timeProvider.GetUtcNow().UtcDateTime);
        if (cancelResult.IsFailure)
        {
            return Result<QuoteRequestSummaryResponse>.Failure(cancelResult.Error!);
        }

        await quoteRequestRepository.SaveAsync(quoteRequest, cancellationToken);
        return Result<QuoteRequestSummaryResponse>.Success(await MarketplaceQuoteHandlerSupport.MapQuoteRequestAsync(quoteRequest, categoryRepository, quoteRepository, null, cancellationToken));
    }
}

public sealed class ListProviderQuoteInboxHandler(
    IQuoteRequestRepository quoteRequestRepository,
    IQuoteRepository quoteRepository,
    IServiceCategoryRepository categoryRepository,
    TimeProvider timeProvider)
{
    public async Task<Result<IReadOnlyList<ProviderQuoteInboxItemResponse>>> HandleAsync(ListProviderQuoteInboxQuery query, CancellationToken cancellationToken)
    {
        var requests = await quoteRequestRepository.ListVisibleForProviderAsync(query.Provider.ProviderProfileId, cancellationToken);
        var categories = (await categoryRepository.ListAllAsync(cancellationToken)).ToDictionary(category => category.Id, StringComparer.OrdinalIgnoreCase);
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var items = new List<ProviderQuoteInboxItemResponse>(requests.Count);

        foreach (var request in requests.OrderByDescending(item => item.SubmittedUtc))
        {
            await MarketplaceQuoteHandlerSupport.ExpireIfNeededAsync(request, quoteRequestRepository, quoteRepository, utcNow, cancellationToken);
            var providerQuote = await quoteRepository.GetByQuoteRequestAndProviderAsync(request.Id, query.Provider.ProviderProfileId, cancellationToken);
            var quoteCount = (await quoteRepository.ListByQuoteRequestAsync(request.Id, cancellationToken)).Count;
            items.Add(MarketplaceQuoteHandlerSupport.MapProviderInboxItem(request, categories.GetValueOrDefault(request.CategoryId), providerQuote is not null, quoteCount));
        }

        return Result<IReadOnlyList<ProviderQuoteInboxItemResponse>>.Success(items);
    }
}

public sealed class SubmitProviderQuoteHandler(
    IQuoteRequestRepository quoteRequestRepository,
    IQuoteRepository quoteRepository,
    IServiceCategoryRepository categoryRepository,
    IServiceOfferingSearchRepository searchRepository,
    TimeProvider timeProvider,
    ILogger<SubmitProviderQuoteHandler> logger)
{
    public async Task<Result<QuoteComparisonItemResponse>> HandleAsync(SubmitProviderQuoteCommand command, CancellationToken cancellationToken)
    {
        var existingByIdempotency = await quoteRepository.GetByIdempotencyKeyAsync(command.Request.IdempotencyKey ?? string.Empty, cancellationToken);
        if (existingByIdempotency is not null)
        {
            return Result<QuoteComparisonItemResponse>.Success(await MarketplaceQuoteHandlerSupport.MapQuoteAsync(existingByIdempotency, searchRepository, cancellationToken));
        }

        var quoteRequest = await quoteRequestRepository.GetByIdAsync(command.QuoteRequestId, cancellationToken);
        if (quoteRequest is null)
        {
            return Result<QuoteComparisonItemResponse>.Failure(new Error("marketplace.quote_request.missing", "The requested quote request could not be found."));
        }

        await MarketplaceQuoteHandlerSupport.ExpireIfNeededAsync(quoteRequest, quoteRequestRepository, quoteRepository, timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        if (!quoteRequest.IsAvailableForProviderResponses(timeProvider.GetUtcNow().UtcDateTime))
        {
            return Result<QuoteComparisonItemResponse>.Failure(new Error("marketplace.quote_request.closed", "This quote request is no longer accepting provider responses."));
        }

        if (!quoteRequest.RequestedProviderIds.Contains(command.Provider.ProviderProfileId, StringComparer.OrdinalIgnoreCase))
        {
            return Result<QuoteComparisonItemResponse>.Failure(new Error("marketplace.quote.forbidden", "This provider is not eligible to respond to the requested quote."));
        }

        var category = await categoryRepository.GetByIdAsync(quoteRequest.CategoryId, cancellationToken);
        if (category is null)
        {
            return Result<QuoteComparisonItemResponse>.Failure(new Error("marketplace.quote_request.category_missing", "The category for this quote request could not be found."));
        }

        var providerValidation = MarketplaceCatalogHandlerSupport.ValidateProviderProjection(command.Provider, category, requireVisible: true);
        if (providerValidation.IsFailure)
        {
            return Result<QuoteComparisonItemResponse>.Failure(providerValidation.Error!);
        }

        var existingQuote = await quoteRepository.GetByQuoteRequestAndProviderAsync(quoteRequest.Id, command.Provider.ProviderProfileId, cancellationToken);
        if (existingQuote is not null)
        {
            return Result<QuoteComparisonItemResponse>.Failure(new Error("marketplace.quote.conflict", "A provider can only submit one quote per request."));
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var timelineResult = MarketplaceQuoteHandlerSupport.CreateUtcRange(
            command.Request.TimelineStartsAtUtc,
            command.Request.TimelineEndsAtUtc,
            "marketplace.quote.timeline_invalid",
            "The quoted timeline must use UTC timestamps.");
        if (timelineResult.IsFailure)
        {
            return Result<QuoteComparisonItemResponse>.Failure(timelineResult.Error!);
        }

        var quoteResult = Quote.Create(
            Guid.NewGuid().ToString("N"),
            quoteRequest.Id,
            command.Provider.ProviderProfileId,
            command.Provider.UserId,
            quoteRequest.CustomerId,
            quoteRequest.CustomerUserId,
            new Money(command.Request.PriceEstimate, command.Request.Currency),
            timelineResult.Value!,
            command.Request.Notes,
            command.Request.VisitRequired,
            command.Request.IdempotencyKey ?? Guid.NewGuid().ToString("N"),
            utcNow);

        if (quoteResult.IsFailure)
        {
            return Result<QuoteComparisonItemResponse>.Failure(quoteResult.Error!);
        }

        var respondResult = quoteRequest.MarkProviderResponded(utcNow);
        if (respondResult.IsFailure)
        {
            return Result<QuoteComparisonItemResponse>.Failure(respondResult.Error!);
        }

        await quoteRepository.SaveAsync(quoteResult.Value!, cancellationToken);
        await quoteRequestRepository.SaveAsync(quoteRequest, cancellationToken);
        logger.LogInformation("Provider {ProviderId} submitted quote {QuoteId} for quote request {QuoteRequestId}.", command.Provider.ProviderProfileId, quoteResult.Value!.Id, quoteRequest.Id);
        return Result<QuoteComparisonItemResponse>.Success(await MarketplaceQuoteHandlerSupport.MapQuoteAsync(quoteResult.Value!, searchRepository, cancellationToken));
    }
}

public sealed class GetCustomerQuoteComparisonHandler(
    IQuoteRequestRepository quoteRequestRepository,
    IQuoteRepository quoteRepository,
    IAcceptedQuoteBookingLookup bookingLookup,
    IServiceCategoryRepository categoryRepository,
    IServiceOfferingSearchRepository searchRepository,
    TimeProvider timeProvider)
{
    public async Task<Result<QuoteComparisonResponse>> HandleAsync(GetCustomerQuoteComparisonQuery query, CancellationToken cancellationToken)
    {
        var quoteRequest = await quoteRequestRepository.GetByIdAsync(query.QuoteRequestId, cancellationToken);
        if (quoteRequest is null)
        {
            return Result<QuoteComparisonResponse>.Failure(new Error("marketplace.quote_request.missing", "The requested quote request could not be found."));
        }

        var ownerValidation = MarketplaceQuoteHandlerSupport.ValidateCustomerOwnership(query.Customer, quoteRequest);
        if (ownerValidation.IsFailure)
        {
            return Result<QuoteComparisonResponse>.Failure(ownerValidation.Error!);
        }

        await MarketplaceQuoteHandlerSupport.ExpireIfNeededAsync(quoteRequest, quoteRequestRepository, quoteRepository, timeProvider.GetUtcNow().UtcDateTime, cancellationToken);

        var quoteRequestResponse = await MarketplaceQuoteHandlerSupport.MapQuoteRequestAsync(quoteRequest, categoryRepository, quoteRepository, bookingLookup, cancellationToken);
        var quotes = await quoteRepository.ListByQuoteRequestAsync(quoteRequest.Id, cancellationToken);
        var quoteResponses = new List<QuoteComparisonItemResponse>(quotes.Count);
        foreach (var quote in quotes.OrderBy(item => item.PriceEstimate.Amount))
        {
            quoteResponses.Add(await MarketplaceQuoteHandlerSupport.MapQuoteAsync(quote, searchRepository, cancellationToken));
        }

        BookingSummaryResponse? acceptedBooking = null;
        if (!string.IsNullOrWhiteSpace(quoteRequest.AcceptedQuoteId))
        {
            acceptedBooking = await bookingLookup.GetAcceptedQuoteBookingAsync(quoteRequest.AcceptedQuoteId, cancellationToken);
        }

        return Result<QuoteComparisonResponse>.Success(new QuoteComparisonResponse(quoteRequestResponse, quoteResponses.ToArray(), acceptedBooking));
    }
}

public sealed class AcceptCustomerQuoteHandler(
    IQuoteRequestRepository quoteRequestRepository,
    IQuoteRepository quoteRepository,
    IQuoteAcceptanceRepository quoteAcceptanceRepository,
    IAcceptedQuoteBookingOrchestrator bookingOrchestrator,
    IAcceptedQuoteBookingLookup bookingLookup,
    IServiceCategoryRepository categoryRepository,
    IServiceOfferingSearchRepository searchRepository,
    TimeProvider timeProvider,
    ILogger<AcceptCustomerQuoteHandler> logger)
{
    public async Task<Result<QuoteComparisonResponse>> HandleAsync(AcceptCustomerQuoteCommand command, CancellationToken cancellationToken)
    {
        var quoteRequest = await quoteRequestRepository.GetByIdAsync(command.QuoteRequestId, cancellationToken);
        if (quoteRequest is null)
        {
            return Result<QuoteComparisonResponse>.Failure(new Error("marketplace.quote_request.missing", "The requested quote request could not be found."));
        }

        var ownerValidation = MarketplaceQuoteHandlerSupport.ValidateCustomerOwnership(command.Customer, quoteRequest);
        if (ownerValidation.IsFailure)
        {
            return Result<QuoteComparisonResponse>.Failure(ownerValidation.Error!);
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        await MarketplaceQuoteHandlerSupport.ExpireIfNeededAsync(quoteRequest, quoteRequestRepository, quoteRepository, utcNow, cancellationToken);

        var targetQuote = await quoteRepository.GetByIdAsync(command.Request.QuoteId, cancellationToken);
        if (targetQuote is null || !string.Equals(targetQuote.QuoteRequestId, quoteRequest.Id, StringComparison.OrdinalIgnoreCase))
        {
            return Result<QuoteComparisonResponse>.Failure(new Error("marketplace.quote.missing", "The requested quote could not be found for this quote request."));
        }

        var acceptanceIdempotencyKey = MarketplaceQuoteHandlerSupport.NormalizeAcceptanceIdempotencyKey(command.Request.IdempotencyKey, quoteRequest.Id, targetQuote.Id);
        var existingAcceptance = await quoteAcceptanceRepository.GetByQuoteRequestAsync(quoteRequest.Id, cancellationToken)
            ?? await quoteAcceptanceRepository.GetByQuoteRequestAndIdempotencyKeyAsync(quoteRequest.Id, acceptanceIdempotencyKey, cancellationToken);

        if (existingAcceptance is not null)
        {
            if (!string.Equals(existingAcceptance.QuoteId, targetQuote.Id, StringComparison.OrdinalIgnoreCase))
            {
                return Result<QuoteComparisonResponse>.Failure(new Error("marketplace.quote_request.conflict", "A different quote has already been accepted for this request."));
            }

            var reconcileExisting = await ReconcileAcceptanceAsync(quoteRequest, targetQuote, existingAcceptance, utcNow, cancellationToken);
            if (reconcileExisting.IsFailure)
            {
                return Result<QuoteComparisonResponse>.Failure(reconcileExisting.Error!);
            }

            var existingBookingEnsure = await EnsureAcceptedBookingAsync(quoteRequest, targetQuote, existingAcceptance, cancellationToken);
            if (existingBookingEnsure.IsFailure)
            {
                return Result<QuoteComparisonResponse>.Failure(existingBookingEnsure.Error!);
            }

            return await BuildComparisonResponseAsync(quoteRequest, categoryRepository, quoteRepository, bookingLookup, searchRepository, cancellationToken);
        }

        if (!string.IsNullOrWhiteSpace(quoteRequest.AcceptedQuoteId))
        {
            if (!string.Equals(quoteRequest.AcceptedQuoteId, targetQuote.Id, StringComparison.OrdinalIgnoreCase))
            {
                return Result<QuoteComparisonResponse>.Failure(new Error("marketplace.quote_request.conflict", "A different quote has already been accepted for this request."));
            }

            var acceptanceResult = QuoteAcceptance.Create(
                Guid.NewGuid().ToString("N"),
                quoteRequest.Id,
                targetQuote.Id,
                quoteRequest.CustomerId,
                Guid.NewGuid().ToString("N"),
                acceptanceIdempotencyKey,
                utcNow);

            if (acceptanceResult.IsFailure)
            {
                return Result<QuoteComparisonResponse>.Failure(acceptanceResult.Error!);
            }

            await quoteAcceptanceRepository.SaveAsync(acceptanceResult.Value!, cancellationToken);
            var reconcileExisting = await ReconcileAcceptanceAsync(quoteRequest, targetQuote, acceptanceResult.Value!, utcNow, cancellationToken);
            if (reconcileExisting.IsFailure)
            {
                return Result<QuoteComparisonResponse>.Failure(reconcileExisting.Error!);
            }

            var existingBookingEnsure = await EnsureAcceptedBookingAsync(quoteRequest, targetQuote, acceptanceResult.Value!, cancellationToken);
            if (existingBookingEnsure.IsFailure)
            {
                return Result<QuoteComparisonResponse>.Failure(existingBookingEnsure.Error!);
            }

            return await BuildComparisonResponseAsync(quoteRequest, categoryRepository, quoteRepository, bookingLookup, searchRepository, cancellationToken);
        }

        if (targetQuote.Status is not QuoteStatus.Submitted and not QuoteStatus.Accepted)
        {
            return Result<QuoteComparisonResponse>.Failure(new Error("marketplace.quote.invalid_state", "Only submitted quotes can be accepted."));
        }

        var acceptanceCreateResult = QuoteAcceptance.Create(
            Guid.NewGuid().ToString("N"),
            quoteRequest.Id,
            targetQuote.Id,
            quoteRequest.CustomerId,
            Guid.NewGuid().ToString("N"),
            acceptanceIdempotencyKey,
            utcNow);

        if (acceptanceCreateResult.IsFailure)
        {
            return Result<QuoteComparisonResponse>.Failure(acceptanceCreateResult.Error!);
        }

        await quoteAcceptanceRepository.SaveAsync(acceptanceCreateResult.Value!, cancellationToken);
        var reconcileResult = await ReconcileAcceptanceAsync(quoteRequest, targetQuote, acceptanceCreateResult.Value!, utcNow, cancellationToken);
        if (reconcileResult.IsFailure)
        {
            return Result<QuoteComparisonResponse>.Failure(reconcileResult.Error!);
        }

        var bookingEnsure = await EnsureAcceptedBookingAsync(quoteRequest, targetQuote, acceptanceCreateResult.Value!, cancellationToken);
        if (bookingEnsure.IsFailure)
        {
            return Result<QuoteComparisonResponse>.Failure(bookingEnsure.Error!);
        }

        logger.LogInformation("Customer {CustomerId} accepted quote {QuoteId} and converged booking {BookingId}.", command.Customer.CustomerProfileId, targetQuote.Id, acceptanceCreateResult.Value!.BookingId);
        return await BuildComparisonResponseAsync(quoteRequest, categoryRepository, quoteRepository, bookingLookup, searchRepository, cancellationToken);
    }

    private async Task<Result> ReconcileAcceptanceAsync(
        QuoteRequest quoteRequest,
        Quote targetQuote,
        QuoteAcceptance acceptance,
        DateTime utcNow,
        CancellationToken cancellationToken)
    {
        if (!string.Equals(acceptance.QuoteRequestId, quoteRequest.Id, StringComparison.OrdinalIgnoreCase)
            || !string.Equals(acceptance.QuoteId, targetQuote.Id, StringComparison.OrdinalIgnoreCase))
        {
            return Result.Failure(new Error("marketplace.quote_acceptance.conflict", "The stored quote acceptance does not match the requested quote."));
        }

        if (targetQuote.Status == QuoteStatus.Submitted)
        {
            var acceptQuoteResult = targetQuote.Accept(utcNow);
            if (acceptQuoteResult.IsFailure)
            {
                return acceptQuoteResult;
            }
        }
        else if (targetQuote.Status != QuoteStatus.Accepted)
        {
            return Result.Failure(new Error("marketplace.quote.invalid_state", "The stored quote cannot be reconciled for acceptance."));
        }

        if (string.IsNullOrWhiteSpace(quoteRequest.AcceptedQuoteId))
        {
            var acceptRequestResult = quoteRequest.AcceptQuote(targetQuote.Id, utcNow);
            if (acceptRequestResult.IsFailure)
            {
                return acceptRequestResult;
            }
        }
        else if (!string.Equals(quoteRequest.AcceptedQuoteId, targetQuote.Id, StringComparison.OrdinalIgnoreCase))
        {
            return Result.Failure(new Error("marketplace.quote_request.conflict", "A different quote has already been accepted for this request."));
        }

        var allQuotes = await quoteRepository.ListByQuoteRequestAsync(quoteRequest.Id, cancellationToken);
        foreach (var otherQuote in allQuotes.Where(item => !string.Equals(item.Id, targetQuote.Id, StringComparison.OrdinalIgnoreCase) && item.Status == QuoteStatus.Submitted))
        {
            var rejectResult = otherQuote.Reject(utcNow);
            if (rejectResult.IsFailure)
            {
                return rejectResult;
            }

            await quoteRepository.SaveAsync(otherQuote, cancellationToken);
        }

        await quoteRepository.SaveAsync(targetQuote, cancellationToken);
        await quoteRequestRepository.SaveAsync(quoteRequest, cancellationToken);
        logger.LogInformation("Reconciled quote acceptance {QuoteRequestId}/{QuoteId} for booking handoff {BookingId}.", quoteRequest.Id, targetQuote.Id, acceptance.BookingId);
        return Result.Success();
    }

    private async Task<Result> EnsureAcceptedBookingAsync(
        QuoteRequest quoteRequest,
        Quote targetQuote,
        QuoteAcceptance acceptance,
        CancellationToken cancellationToken)
    {
        var providerDocument = quoteRequest.OfferingId is not null
            ? await searchRepository.GetByOfferingIdAsync(quoteRequest.OfferingId, cancellationToken)
            : (await searchRepository.ListByProviderIdsAsync([targetQuote.ProviderId], cancellationToken))
                .FirstOrDefault(document => string.Equals(document.CategoryId, quoteRequest.CategoryId, StringComparison.OrdinalIgnoreCase));

        var bookingResult = await bookingOrchestrator.EnsureAcceptedQuoteBookingAsync(
            new AcceptedQuoteBookingHandoff(
                acceptance.BookingId,
                targetQuote.Id,
                quoteRequest.Id,
                quoteRequest.OfferingId,
                quoteRequest.CategoryId,
                providerDocument?.Title ?? "Quoted service",
                quoteRequest.CustomerId,
                quoteRequest.CustomerUserId,
                targetQuote.ProviderId,
                targetQuote.ProviderUserId,
                providerDocument?.ProviderPublicSlug ?? targetQuote.ProviderId,
                providerDocument?.ProviderDisplayName ?? "Provider",
                quoteRequest.CoverageZoneCode,
                targetQuote.TimelineEstimate.StartsAtUtc,
                targetQuote.TimelineEstimate.EndsAtUtc,
                targetQuote.PriceEstimate.Amount,
                targetQuote.PriceEstimate.Currency,
                providerDocument?.PricingModel ?? "QuoteAccepted",
                targetQuote.VisitRequired,
                quoteRequest.Description,
                targetQuote.Notes,
                acceptance.IdempotencyKey,
                acceptance.CreatedUtc),
            cancellationToken);

        return bookingResult.IsFailure ? Result.Failure(bookingResult.Error!) : Result.Success();
    }

    private static Task<Result<QuoteComparisonResponse>> BuildComparisonResponseAsync(
        QuoteRequest quoteRequest,
        IServiceCategoryRepository categoryRepository,
        IQuoteRepository quoteRepository,
        IAcceptedQuoteBookingLookup bookingLookup,
        IServiceOfferingSearchRepository searchRepository,
        CancellationToken cancellationToken)
        => new GetCustomerQuoteComparisonHandler(new InlineQuoteRequestRepository(quoteRequest), quoteRepository, bookingLookup, categoryRepository, searchRepository, TimeProvider.System)
            .HandleAsync(new GetCustomerQuoteComparisonQuery(quoteRequest.Id, new CustomerMarketplaceActor(quoteRequest.CustomerUserId, quoteRequest.CustomerId)), cancellationToken);

    private sealed class InlineQuoteRequestRepository(QuoteRequest quoteRequest) : IQuoteRequestRepository
    {
        public Task<QuoteRequest?> GetByIdAsync(string quoteRequestId, CancellationToken cancellationToken) => Task.FromResult<QuoteRequest?>(quoteRequest);
        public Task<QuoteRequest?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken) => Task.FromResult<QuoteRequest?>(string.Equals(quoteRequest.IdempotencyKey, idempotencyKey, StringComparison.OrdinalIgnoreCase) ? quoteRequest : null);
        public Task<IReadOnlyList<QuoteRequest>> ListForCustomerAsync(string customerId, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<QuoteRequest>>([quoteRequest]);
        public Task<IReadOnlyList<QuoteRequest>> ListVisibleForProviderAsync(string providerId, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<QuoteRequest>>([quoteRequest]);
        public Task SaveAsync(QuoteRequest quoteRequest, CancellationToken cancellationToken) => Task.CompletedTask;
    }
}

internal static class MarketplaceQuoteHandlerSupport
{
    internal const string QuoteConversationEntityType = "quote-request-provider";

    internal static Result ValidateCustomerOwnership(CustomerMarketplaceActor customer, QuoteRequest quoteRequest)
        => string.Equals(customer.CustomerProfileId, quoteRequest.CustomerId, StringComparison.OrdinalIgnoreCase)
            ? Result.Success()
            : Result.Failure(new Error("marketplace.quote_request.forbidden", "This customer cannot access the requested quote request."));

    internal static Result<QuoteRequestUrgency> ParseUrgency(string value)
        => Enum.TryParse<QuoteRequestUrgency>(value?.Trim(), true, out var urgency)
            ? Result<QuoteRequestUrgency>.Success(urgency)
            : Result<QuoteRequestUrgency>.Failure(new Error("marketplace.quote_request.urgency_invalid", "The requested quote urgency is not supported."));

    internal static Result<UtcDateTimeRange> CreateUtcRange(DateTime startsAtUtc, DateTime endsAtUtc, string errorCode, string errorMessage)
    {
        try
        {
            return Result<UtcDateTimeRange>.Success(new UtcDateTimeRange(startsAtUtc, endsAtUtc));
        }
        catch (ArgumentException)
        {
            return Result<UtcDateTimeRange>.Failure(new Error(errorCode, errorMessage));
        }
    }

    internal static async Task<Result<IReadOnlyList<ProviderQuoteRoutingCandidate>>> ResolveRoutingCandidatesAsync(CreateQuoteRequestRequest request, ServiceCategory category, IServiceOfferingSearchRepository searchRepository, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.OfferingId))
        {
            var offeringDocument = await searchRepository.GetByOfferingIdAsync(request.OfferingId.Trim(), cancellationToken);
            if (offeringDocument is null
                || !offeringDocument.Searchable
                || !offeringDocument.QuoteRequired
                || !string.Equals(offeringDocument.CategoryId, category.Id, StringComparison.OrdinalIgnoreCase)
                || !offeringDocument.CoverageZoneCodes.Contains(request.CoverageZoneCode.Trim().ToUpperInvariant(), StringComparer.OrdinalIgnoreCase))
            {
                return Result<IReadOnlyList<ProviderQuoteRoutingCandidate>>.Failure(new Error("marketplace.quote_request.offering_routing_invalid", "The selected offering is not currently eligible for quote routing in the requested zone."));
            }

            var requestedProviderIds = request.RequestedProviderIds
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Select(value => value.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            if (requestedProviderIds.Length > 0
                && (requestedProviderIds.Length != 1
                    || !string.Equals(requestedProviderIds[0], offeringDocument.ProviderId, StringComparison.OrdinalIgnoreCase)))
            {
                return Result<IReadOnlyList<ProviderQuoteRoutingCandidate>>.Failure(new Error("marketplace.quote_request.offering_routing_conflict", "Offering-specific quote requests cannot target providers outside the selected offering."));
            }

            return Result<IReadOnlyList<ProviderQuoteRoutingCandidate>>.Success(
                [
                    new ProviderQuoteRoutingCandidate(
                        offeringDocument.ProviderId,
                        offeringDocument.ProviderUserId,
                        offeringDocument.ProviderPublicSlug,
                        offeringDocument.ProviderDisplayName,
                        offeringDocument.ProviderBusinessName,
                        offeringDocument.IsVerified,
                        offeringDocument.CustomerVisibleTrustSummary,
                        offeringDocument.TrustBadges,
                        offeringDocument.CoverageZoneCodes)
                ]);
        }

        if (request.RequestedProviderIds.Length > 0)
        {
            var providerDocuments = await searchRepository.ListByProviderIdsAsync(request.RequestedProviderIds, cancellationToken);
            var candidates = providerDocuments
                .Where(document => document.Searchable
                    && document.QuoteRequired
                    && string.Equals(document.CategoryId, category.Id, StringComparison.OrdinalIgnoreCase)
                    && document.CoverageZoneCodes.Contains(request.CoverageZoneCode.Trim().ToUpperInvariant(), StringComparer.OrdinalIgnoreCase))
                .GroupBy(document => document.ProviderId, StringComparer.OrdinalIgnoreCase)
                .Select(group => group.First())
                .Select(document => new ProviderQuoteRoutingCandidate(document.ProviderId, document.ProviderUserId, document.ProviderPublicSlug, document.ProviderDisplayName, document.ProviderBusinessName, document.IsVerified, document.CustomerVisibleTrustSummary, document.TrustBadges, document.CoverageZoneCodes))
                .ToArray();

            return candidates.Length == 0
                ? Result<IReadOnlyList<ProviderQuoteRoutingCandidate>>.Failure(new Error("marketplace.quote_request.no_matching_providers", "No eligible providers matched the requested category and zone."))
                : Result<IReadOnlyList<ProviderQuoteRoutingCandidate>>.Success(candidates);
        }

        var routedCandidates = await searchRepository.ListQuoteRoutingCandidatesAsync(category.Id, request.CoverageZoneCode.Trim().ToUpperInvariant(), 5, cancellationToken);
        return routedCandidates.Count == 0
            ? Result<IReadOnlyList<ProviderQuoteRoutingCandidate>>.Failure(new Error("marketplace.quote_request.no_matching_providers", "No eligible providers matched the requested category and zone."))
            : Result<IReadOnlyList<ProviderQuoteRoutingCandidate>>.Success(routedCandidates);
    }

    internal static async Task ExpireIfNeededAsync(QuoteRequest quoteRequest, IQuoteRequestRepository quoteRequestRepository, IQuoteRepository quoteRepository, DateTime utcNow, CancellationToken cancellationToken)
    {
        if (!quoteRequest.ShouldExpireAt(utcNow))
        {
            return;
        }

        quoteRequest.Expire(utcNow);
        await quoteRequestRepository.SaveAsync(quoteRequest, cancellationToken);

        var pendingQuotes = await quoteRepository.ListByQuoteRequestAsync(quoteRequest.Id, cancellationToken);
        foreach (var quote in pendingQuotes.Where(item => item.Status == QuoteStatus.Submitted))
        {
            quote.Expire(utcNow);
            await quoteRepository.SaveAsync(quote, cancellationToken);
        }
    }

    internal static ProviderQuoteInboxItemResponse MapProviderInboxItem(QuoteRequest quoteRequest, ServiceCategory? category, bool alreadyQuoted, int quoteCount)
        => new(
            quoteRequest.Id,
            quoteRequest.CustomerUserId,
            quoteRequest.CategoryId,
            category?.Name ?? "Unknown category",
            quoteRequest.OfferingId,
            quoteRequest.CoverageZoneCode,
            quoteRequest.PreferredServiceWindow.StartsAtUtc,
            quoteRequest.PreferredServiceWindow.EndsAtUtc,
            quoteRequest.Description,
            quoteRequest.Urgency.ToString(),
            quoteRequest.BudgetMin,
            quoteRequest.BudgetMax,
            quoteRequest.Currency,
            quoteRequest.Status.ToString(),
            alreadyQuoted,
            quoteCount,
            quoteRequest.SubmittedUtc,
            quoteRequest.ExpiresAtUtc);

    internal static async Task<QuoteRequestSummaryResponse> MapQuoteRequestAsync(QuoteRequest quoteRequest, IServiceCategoryRepository categoryRepository, IQuoteRepository? quoteRepository, IAcceptedQuoteBookingLookup? bookingLookup, CancellationToken cancellationToken)
    {
        var category = await categoryRepository.GetByIdAsync(quoteRequest.CategoryId, cancellationToken);
        var quoteCount = quoteRepository is null ? 0 : (await quoteRepository.ListByQuoteRequestAsync(quoteRequest.Id, cancellationToken)).Count;
        string? acceptedBookingId = null;
        if (bookingLookup is not null && !string.IsNullOrWhiteSpace(quoteRequest.AcceptedQuoteId))
        {
            acceptedBookingId = (await bookingLookup.GetAcceptedQuoteBookingAsync(quoteRequest.AcceptedQuoteId, cancellationToken))?.Id;
        }

        return new QuoteRequestSummaryResponse(
            quoteRequest.Id,
            quoteRequest.CustomerId,
            quoteRequest.CategoryId,
            category?.Name ?? "Unknown category",
            quoteRequest.OfferingId,
            quoteRequest.CoverageZoneCode,
            quoteRequest.PreferredServiceWindow.StartsAtUtc,
            quoteRequest.PreferredServiceWindow.EndsAtUtc,
            quoteRequest.Description,
            quoteRequest.Urgency.ToString(),
            quoteRequest.BudgetMin,
            quoteRequest.BudgetMax,
            quoteRequest.Currency,
            quoteRequest.Status.ToString(),
            quoteRequest.RequestedProviderIds.ToArray(),
            quoteRequest.AttachmentStorageKeys.ToArray(),
            quoteCount,
            quoteRequest.SubmittedUtc,
            quoteRequest.UpdatedUtc,
            quoteRequest.ExpiresAtUtc,
            quoteRequest.ClosedUtc,
            quoteRequest.AcceptedQuoteId,
            acceptedBookingId);
    }

    internal static async Task<QuoteComparisonItemResponse> MapQuoteAsync(Quote quote, IServiceOfferingSearchRepository searchRepository, CancellationToken cancellationToken)
    {
        var providerDocument = (await searchRepository.ListByProviderIdsAsync([quote.ProviderId], cancellationToken)).FirstOrDefault();
        return new QuoteComparisonItemResponse(
            quote.Id,
            quote.QuoteRequestId,
            quote.ProviderId,
            quote.ProviderUserId,
            providerDocument?.ProviderPublicSlug ?? string.Empty,
            providerDocument?.ProviderDisplayName ?? "Provider",
            providerDocument?.ProviderBusinessName ?? "Provider",
            providerDocument?.CustomerVisibleTrustSummary ?? "Provider trust summary pending.",
            providerDocument?.TrustBadges ?? [],
            providerDocument?.IsVerified ?? false,
            quote.PriceEstimate.Amount,
            quote.PriceEstimate.Currency,
            quote.TimelineEstimate.StartsAtUtc,
            quote.TimelineEstimate.EndsAtUtc,
            quote.Notes,
            quote.VisitRequired,
            quote.Status.ToString(),
            quote.SubmittedUtc,
            quote.UpdatedUtc,
            QuoteConversationEntityType,
            BuildConversationEntityId(quote.QuoteRequestId, quote.ProviderId));
    }

    internal static string BuildConversationEntityId(string quoteRequestId, string providerId)
        => $"{quoteRequestId}:{providerId}";

    internal static string NormalizeAcceptanceIdempotencyKey(string? requestedKey, string quoteRequestId, string quoteId)
        => string.IsNullOrWhiteSpace(requestedKey)
            ? $"{quoteRequestId}:{quoteId}:accept"
            : requestedKey.Trim();
}
