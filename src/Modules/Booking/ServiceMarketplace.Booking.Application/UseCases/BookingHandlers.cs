using Microsoft.Extensions.Logging;
using ServiceMarketplace.Booking.Application.Abstractions;
using ServiceMarketplace.Booking.Domain;
using ServiceMarketplace.Contracts.Booking;
using ServiceMarketplace.Contracts.Parties;
using ServiceMarketplace.Contracts.Marketplace;
using ServiceMarketplace.Contracts.Reputation;
using ServiceMarketplace.SharedKernel.Primitives;
using ServiceMarketplace.SharedKernel.Results;
using BookingAggregate = ServiceMarketplace.Booking.Domain.Booking;

namespace ServiceMarketplace.Booking.Application.UseCases;

public sealed record CreateAcceptedQuoteBookingCommand(AcceptedQuoteBookingHandoff Handoff);
public sealed record CreateInstantBookingCommand(CustomerBookingActor Customer, InstantBookingOfferingSnapshot Offering, CreateInstantBookingRequest Request);
public sealed record ListCustomerBookingsQuery(CustomerBookingActor Customer);
public sealed record GetCustomerBookingDetailQuery(string BookingId, CustomerBookingActor Customer);
public sealed record GetCustomerBookingReviewContextQuery(string BookingId, CustomerBookingActor Customer);
public sealed record ConfirmCustomerBookingCommand(string BookingId, CustomerBookingActor Customer, ConfirmCustomerBookingRequest Request);
public sealed record CancelCustomerBookingCommand(string BookingId, CustomerBookingActor Customer, CancelBookingRequest Request);
public sealed record RequestCustomerBookingRescheduleCommand(string BookingId, CustomerBookingActor Customer, RescheduleBookingRequest Request);
public sealed record AcceptCustomerBookingRescheduleCommand(string BookingId, CustomerBookingActor Customer, string? IdempotencyKey);
public sealed record DeclineCustomerBookingRescheduleCommand(string BookingId, CustomerBookingActor Customer, string? IdempotencyKey);
public sealed record ListProviderBookingsQuery(ProviderBookingProjection Provider);
public sealed record GetProviderBookingDetailQuery(string BookingId, ProviderBookingProjection Provider);
public sealed record AcceptProviderBookingCommand(string BookingId, ProviderBookingProjection Provider, ProviderBookingDecisionRequest Request);
public sealed record RejectProviderBookingCommand(string BookingId, ProviderBookingProjection Provider, RejectBookingRequest Request);
public sealed record RequestProviderBookingRescheduleCommand(string BookingId, ProviderAvailabilitySnapshot ProviderAvailability, RescheduleBookingRequest Request);
public sealed record AcceptProviderBookingRescheduleCommand(string BookingId, ProviderAvailabilitySnapshot ProviderAvailability, string? IdempotencyKey);
public sealed record DeclineProviderBookingRescheduleCommand(string BookingId, ProviderBookingProjection Provider, string? IdempotencyKey);
public sealed record StartProviderBookingCommand(string BookingId, ProviderBookingProjection Provider, string? IdempotencyKey);
public sealed record UploadProviderBookingEvidenceCommand(string BookingId, ProviderBookingProjection Provider, UploadBookingEvidenceRequest Request);
public sealed record CompleteProviderBookingCommand(string BookingId, ProviderBookingProjection Provider, CompleteBookingRequest Request);
public sealed record ListAdminBookingsQuery(string? Status);
public sealed record GetAdminBookingDetailQuery(string BookingId);
public sealed record GetProviderBookingScheduleQuery(ProviderAvailabilitySnapshot ProviderAvailability);

public sealed class CreateAcceptedQuoteBookingHandler(
    IBookingRepository bookingRepository)
{
    public async Task<Result<BookingSummaryResponse>> HandleAsync(CreateAcceptedQuoteBookingCommand command, CancellationToken cancellationToken)
    {
        var existing = await bookingRepository.GetByQuoteIdAsync(command.Handoff.QuoteId, cancellationToken);
        if (existing is not null)
        {
            return Result<BookingSummaryResponse>.Success(BookingHandlerSupport.MapBookingSummary(existing));
        }

        var scheduledWindowResult = BookingHandlerSupport.CreateUtcRange(
            command.Handoff.ScheduledStartsAtUtc,
            command.Handoff.ScheduledEndsAtUtc,
            "marketplace.booking.schedule_invalid",
            "The scheduled booking window must use UTC timestamps.");
        if (scheduledWindowResult.IsFailure)
        {
            return Result<BookingSummaryResponse>.Failure(scheduledWindowResult.Error!);
        }

        var priceSnapshotResult = BookingPriceSnapshot.Create(
            new Money(command.Handoff.PriceAmount, command.Handoff.Currency),
            command.Handoff.PricingModel);
        if (priceSnapshotResult.IsFailure)
        {
            return Result<BookingSummaryResponse>.Failure(priceSnapshotResult.Error!);
        }

        var bookingResult = BookingAggregate.CreateFromAcceptedQuote(
            command.Handoff.BookingId,
            command.Handoff.QuoteId,
            command.Handoff.QuoteRequestId,
            command.Handoff.OfferingId,
            command.Handoff.CategoryId,
            command.Handoff.ServiceTitle,
            command.Handoff.CustomerId,
            command.Handoff.CustomerUserId,
            command.Handoff.ProviderId,
            command.Handoff.ProviderUserId,
            command.Handoff.ProviderPublicSlug,
            command.Handoff.ProviderDisplayName,
            command.Handoff.CoverageZoneCode,
            scheduledWindowResult.Value!,
            priceSnapshotResult.Value!,
            command.Handoff.VisitRequired,
            command.Handoff.CustomerNotes,
            command.Handoff.ProviderNotes,
            command.Handoff.IdempotencyKey,
            command.Handoff.AcceptedUtc);

        if (bookingResult.IsFailure)
        {
            return Result<BookingSummaryResponse>.Failure(bookingResult.Error!);
        }

        await bookingRepository.SaveAsync(bookingResult.Value!, cancellationToken);
        return Result<BookingSummaryResponse>.Success(BookingHandlerSupport.MapBookingSummary(bookingResult.Value!));
    }
}

public sealed class AcceptedQuoteBookingOrchestrator(CreateAcceptedQuoteBookingHandler handler) : IAcceptedQuoteBookingOrchestrator
{
    public Task<Result<BookingSummaryResponse>> EnsureAcceptedQuoteBookingAsync(AcceptedQuoteBookingHandoff handoff, CancellationToken cancellationToken)
        => handler.HandleAsync(new CreateAcceptedQuoteBookingCommand(handoff), cancellationToken);
}

public sealed class AcceptedQuoteBookingLookupService(IBookingRepository bookingRepository) : IAcceptedQuoteBookingLookup
{
    public async Task<BookingSummaryResponse?> GetAcceptedQuoteBookingAsync(string quoteId, CancellationToken cancellationToken)
    {
        var booking = await bookingRepository.GetByQuoteIdAsync(quoteId, cancellationToken);
        return booking is null ? null : BookingHandlerSupport.MapBookingSummary(booking);
    }
}

public sealed class CreateInstantBookingHandler(
    IBookingRepository bookingRepository,
    TimeProvider timeProvider,
    ILogger<CreateInstantBookingHandler> logger)
{
    public async Task<Result<BookingDetailResponse>> HandleAsync(CreateInstantBookingCommand command, CancellationToken cancellationToken)
    {
        var idempotencyKey = BookingHandlerSupport.NormalizeActionIdempotencyKey(command.Request.IdempotencyKey, "instant-booking", command.Request.OfferingId);
        var existing = await bookingRepository.GetByIdempotencyKeyAsync(idempotencyKey, cancellationToken);
        if (existing is not null)
        {
            return Result<BookingDetailResponse>.Success(await BookingHandlerSupport.MapBookingDetailAsync(existing, cancellationToken));
        }

        if (!command.Offering.InstantBookEligible)
        {
            return Result<BookingDetailResponse>.Failure(new Error("marketplace.booking.offering_unavailable", "The selected offering is not currently available for instant booking."));
        }

        var scheduledWindowResult = BookingHandlerSupport.CreateUtcRange(
            command.Request.ScheduledStartsAtUtc,
            command.Request.ScheduledEndsAtUtc,
            "marketplace.booking.schedule_invalid",
            "The scheduled booking window must use UTC timestamps.");
        if (scheduledWindowResult.IsFailure)
        {
            return Result<BookingDetailResponse>.Failure(scheduledWindowResult.Error!);
        }

        var scheduledWindow = scheduledWindowResult.Value!;
        var availabilityValidation = BookingHandlerSupport.ValidateInstantBookingWindow(command.Offering, command.Request.CoverageZoneCode, scheduledWindow);
        if (availabilityValidation.IsFailure)
        {
            return Result<BookingDetailResponse>.Failure(availabilityValidation.Error!);
        }

        var addressResult = BookingHandlerSupport.MapAddress(command.Request.Address);
        if (addressResult.IsFailure)
        {
            return Result<BookingDetailResponse>.Failure(addressResult.Error!);
        }

        var priceSnapshotResult = BookingHandlerSupport.CreateInstantPriceSnapshot(command.Offering);
        if (priceSnapshotResult.IsFailure)
        {
            return Result<BookingDetailResponse>.Failure(priceSnapshotResult.Error!);
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var conflictValidation = await BookingHandlerSupport.ValidateProviderConflictsAsync(bookingRepository, command.Offering.ProviderId, scheduledWindow, null, cancellationToken);
        if (conflictValidation.IsFailure)
        {
            return Result<BookingDetailResponse>.Failure(conflictValidation.Error!);
        }

        var bookingResult = BookingAggregate.CreateInstantBooking(
            Guid.NewGuid().ToString("N"),
            command.Offering.OfferingId,
            command.Offering.CategoryId,
            command.Offering.Title,
            command.Customer.CustomerProfileId,
            command.Customer.UserId,
            command.Offering.ProviderId,
            command.Offering.ProviderUserId,
            command.Offering.ProviderPublicSlug,
            command.Offering.ProviderDisplayName,
            command.Request.CoverageZoneCode,
            scheduledWindow,
            addressResult.Value!,
            priceSnapshotResult.Value!,
            command.Request.CustomerNotes,
            idempotencyKey,
            utcNow);

        if (bookingResult.IsFailure)
        {
            return Result<BookingDetailResponse>.Failure(bookingResult.Error!);
        }

        await bookingRepository.SaveAsync(bookingResult.Value!, cancellationToken);
        logger.LogInformation("Created instant booking {BookingId} for customer {CustomerId} and provider {ProviderId}.", bookingResult.Value!.Id, command.Customer.CustomerProfileId, command.Offering.ProviderId);
        return Result<BookingDetailResponse>.Success(await BookingHandlerSupport.MapBookingDetailAsync(bookingResult.Value!, cancellationToken));
    }
}

public sealed class ListCustomerBookingsHandler(IBookingRepository bookingRepository)
{
    public async Task<Result<IReadOnlyList<BookingSummaryResponse>>> HandleAsync(ListCustomerBookingsQuery query, CancellationToken cancellationToken)
        => Result<IReadOnlyList<BookingSummaryResponse>>.Success((await bookingRepository.ListForCustomerAsync(query.Customer.CustomerProfileId, cancellationToken))
            .OrderByDescending(item => item.CreatedUtc)
            .Select(BookingHandlerSupport.MapBookingSummary)
            .ToArray());
}

public sealed class GetCustomerBookingDetailHandler(IBookingRepository bookingRepository)
{
    public async Task<Result<BookingDetailResponse>> HandleAsync(GetCustomerBookingDetailQuery query, CancellationToken cancellationToken)
    {
        var booking = await bookingRepository.GetByIdAsync(query.BookingId, cancellationToken);
        if (booking is null)
        {
            return Result<BookingDetailResponse>.Failure(new Error("marketplace.booking.missing", "The requested booking could not be found."));
        }

        var ownerValidation = BookingHandlerSupport.ValidateCustomerOwnership(query.Customer, booking);
        if (ownerValidation.IsFailure)
        {
            return Result<BookingDetailResponse>.Failure(ownerValidation.Error!);
        }

        return Result<BookingDetailResponse>.Success(await BookingHandlerSupport.MapBookingDetailAsync(booking, cancellationToken));
    }
}

public sealed class GetCustomerBookingReviewContextHandler(IBookingRepository bookingRepository)
{
    public async Task<Result<CustomerBookingReviewContextResponse>> HandleAsync(GetCustomerBookingReviewContextQuery query, CancellationToken cancellationToken)
    {
        var booking = await bookingRepository.GetByIdAsync(query.BookingId, cancellationToken);
        if (booking is null)
        {
            return Result<CustomerBookingReviewContextResponse>.Failure(new Error("marketplace.booking.missing", "The requested booking could not be found."));
        }

        var ownerValidation = BookingHandlerSupport.ValidateCustomerOwnership(query.Customer, booking);
        if (ownerValidation.IsFailure)
        {
            return Result<CustomerBookingReviewContextResponse>.Failure(ownerValidation.Error!);
        }

        return Result<CustomerBookingReviewContextResponse>.Success(new CustomerBookingReviewContextResponse(
            booking.Id,
            booking.ProviderId,
            booking.CustomerId,
            BookingHandlerSupport.CanCustomerSubmitReview(booking),
            null));
    }
}

public sealed class ConfirmCustomerBookingHandler(
    IBookingRepository bookingRepository,
    IBookingActionRepository bookingActionRepository,
    TimeProvider timeProvider)
{
    public async Task<Result<BookingDetailResponse>> HandleAsync(ConfirmCustomerBookingCommand command, CancellationToken cancellationToken)
    {
        var booking = await bookingRepository.GetByIdAsync(command.BookingId, cancellationToken);
        if (booking is null)
        {
            return Result<BookingDetailResponse>.Failure(new Error("marketplace.booking.missing", "The requested booking could not be found."));
        }

        var ownerValidation = BookingHandlerSupport.ValidateCustomerOwnership(command.Customer, booking);
        if (ownerValidation.IsFailure)
        {
            return Result<BookingDetailResponse>.Failure(ownerValidation.Error!);
        }

        var idempotencyKey = BookingHandlerSupport.NormalizeActionIdempotencyKey(command.Request.IdempotencyKey, "booking-confirm", booking.Id);
        var existingAction = await bookingActionRepository.GetByBookingActionAndIdempotencyKeyAsync(booking.Id, "CustomerConfirm", idempotencyKey, cancellationToken);
        if (existingAction is not null || booking.Status == BookingStatus.AwaitingProviderConfirmation)
        {
            return Result<BookingDetailResponse>.Success(await BookingHandlerSupport.MapBookingDetailAsync(booking, cancellationToken));
        }

        var addressResult = BookingHandlerSupport.MapAddress(command.Request.Address);
        if (addressResult.IsFailure)
        {
            return Result<BookingDetailResponse>.Failure(addressResult.Error!);
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var confirmResult = booking.ConfirmByCustomer(addressResult.Value!, command.Request.CustomerNotes, utcNow);
        if (confirmResult.IsFailure)
        {
            return Result<BookingDetailResponse>.Failure(confirmResult.Error!);
        }

        await bookingRepository.SaveAsync(booking, cancellationToken);
        await bookingActionRepository.SaveAsync(new BookingActionRecord(Guid.NewGuid().ToString("N"), booking.Id, "CustomerConfirm", idempotencyKey, booking.Status.ToString(), utcNow), cancellationToken);
        return Result<BookingDetailResponse>.Success(await BookingHandlerSupport.MapBookingDetailAsync(booking, cancellationToken));
    }
}

public sealed class CancelCustomerBookingHandler(
    IBookingRepository bookingRepository,
    IBookingActionRepository bookingActionRepository,
    TimeProvider timeProvider)
{
    public async Task<Result<BookingDetailResponse>> HandleAsync(CancelCustomerBookingCommand command, CancellationToken cancellationToken)
    {
        var booking = await bookingRepository.GetByIdAsync(command.BookingId, cancellationToken);
        if (booking is null)
        {
            return Result<BookingDetailResponse>.Failure(new Error("marketplace.booking.missing", "The requested booking could not be found."));
        }

        var ownerValidation = BookingHandlerSupport.ValidateCustomerOwnership(command.Customer, booking);
        if (ownerValidation.IsFailure)
        {
            return Result<BookingDetailResponse>.Failure(ownerValidation.Error!);
        }

        var idempotencyKey = BookingHandlerSupport.NormalizeActionIdempotencyKey(command.Request.IdempotencyKey, "booking-cancel", booking.Id);
        var existingAction = await bookingActionRepository.GetByBookingActionAndIdempotencyKeyAsync(booking.Id, "CustomerCancel", idempotencyKey, cancellationToken);
        if (existingAction is not null || booking.Status == BookingStatus.Cancelled)
        {
            return Result<BookingDetailResponse>.Success(await BookingHandlerSupport.MapBookingDetailAsync(booking, cancellationToken));
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var cancelResult = booking.CancelByCustomer(command.Request.Reason, utcNow);
        if (cancelResult.IsFailure)
        {
            return Result<BookingDetailResponse>.Failure(cancelResult.Error!);
        }

        await bookingRepository.SaveAsync(booking, cancellationToken);
        await bookingActionRepository.SaveAsync(new BookingActionRecord(Guid.NewGuid().ToString("N"), booking.Id, "CustomerCancel", idempotencyKey, booking.Status.ToString(), utcNow), cancellationToken);
        return Result<BookingDetailResponse>.Success(await BookingHandlerSupport.MapBookingDetailAsync(booking, cancellationToken));
    }
}

public sealed class RequestCustomerBookingRescheduleHandler(
    IBookingRepository bookingRepository,
    IBookingActionRepository bookingActionRepository,
    TimeProvider timeProvider)
{
    public async Task<Result<BookingDetailResponse>> HandleAsync(RequestCustomerBookingRescheduleCommand command, CancellationToken cancellationToken)
    {
        var booking = await bookingRepository.GetByIdAsync(command.BookingId, cancellationToken);
        if (booking is null)
        {
            return Result<BookingDetailResponse>.Failure(new Error("marketplace.booking.missing", "The requested booking could not be found."));
        }

        var ownerValidation = BookingHandlerSupport.ValidateCustomerOwnership(command.Customer, booking);
        if (ownerValidation.IsFailure)
        {
            return Result<BookingDetailResponse>.Failure(ownerValidation.Error!);
        }

        var idempotencyKey = BookingHandlerSupport.NormalizeActionIdempotencyKey(command.Request.IdempotencyKey, "customer-reschedule", booking.Id);
        var existingAction = await bookingActionRepository.GetByBookingActionAndIdempotencyKeyAsync(booking.Id, "CustomerReschedule", idempotencyKey, cancellationToken);
        if (existingAction is not null || booking.Status == BookingStatus.ReschedulePending)
        {
            return Result<BookingDetailResponse>.Success(await BookingHandlerSupport.MapBookingDetailAsync(booking, cancellationToken));
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var proposedWindowResult = BookingHandlerSupport.CreateUtcRange(
            command.Request.RequestedStartsAtUtc,
            command.Request.RequestedEndsAtUtc,
            "marketplace.booking.reschedule_invalid",
            "The requested reschedule window must use UTC timestamps.");
        if (proposedWindowResult.IsFailure)
        {
            return Result<BookingDetailResponse>.Failure(proposedWindowResult.Error!);
        }

        var rescheduleResult = booking.ProposeReschedule(
            BookingActor.Customer,
            proposedWindowResult.Value!,
            command.Request.Note,
            utcNow);

        if (rescheduleResult.IsFailure)
        {
            return Result<BookingDetailResponse>.Failure(rescheduleResult.Error!);
        }

        await bookingRepository.SaveAsync(booking, cancellationToken);
        await bookingActionRepository.SaveAsync(new BookingActionRecord(Guid.NewGuid().ToString("N"), booking.Id, "CustomerReschedule", idempotencyKey, booking.Status.ToString(), utcNow), cancellationToken);
        return Result<BookingDetailResponse>.Success(await BookingHandlerSupport.MapBookingDetailAsync(booking, cancellationToken));
    }
}

public sealed class AcceptCustomerBookingRescheduleHandler(
    IBookingRepository bookingRepository,
    IBookingActionRepository bookingActionRepository,
    TimeProvider timeProvider)
{
    public async Task<Result<BookingDetailResponse>> HandleAsync(AcceptCustomerBookingRescheduleCommand command, CancellationToken cancellationToken)
    {
        var booking = await bookingRepository.GetByIdAsync(command.BookingId, cancellationToken);
        if (booking is null)
        {
            return Result<BookingDetailResponse>.Failure(new Error("marketplace.booking.missing", "The requested booking could not be found."));
        }

        var ownerValidation = BookingHandlerSupport.ValidateCustomerOwnership(command.Customer, booking);
        if (ownerValidation.IsFailure)
        {
            return Result<BookingDetailResponse>.Failure(ownerValidation.Error!);
        }

        var idempotencyKey = BookingHandlerSupport.NormalizeActionIdempotencyKey(command.IdempotencyKey, "customer-reschedule-accept", booking.Id);
        var existingAction = await bookingActionRepository.GetByBookingActionAndIdempotencyKeyAsync(booking.Id, "CustomerAcceptReschedule", idempotencyKey, cancellationToken);
        if (existingAction is not null || booking.Status is BookingStatus.Confirmed or BookingStatus.AwaitingProviderConfirmation)
        {
            return Result<BookingDetailResponse>.Success(await BookingHandlerSupport.MapBookingDetailAsync(booking, cancellationToken));
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var acceptResult = booking.AcceptReschedule(BookingActor.Customer, utcNow);
        if (acceptResult.IsFailure)
        {
            return Result<BookingDetailResponse>.Failure(acceptResult.Error!);
        }

        await bookingRepository.SaveAsync(booking, cancellationToken);
        await bookingActionRepository.SaveAsync(new BookingActionRecord(Guid.NewGuid().ToString("N"), booking.Id, "CustomerAcceptReschedule", idempotencyKey, booking.Status.ToString(), utcNow), cancellationToken);
        return Result<BookingDetailResponse>.Success(await BookingHandlerSupport.MapBookingDetailAsync(booking, cancellationToken));
    }
}

public sealed class DeclineCustomerBookingRescheduleHandler(
    IBookingRepository bookingRepository,
    IBookingActionRepository bookingActionRepository,
    TimeProvider timeProvider)
{
    public async Task<Result<BookingDetailResponse>> HandleAsync(DeclineCustomerBookingRescheduleCommand command, CancellationToken cancellationToken)
    {
        var booking = await bookingRepository.GetByIdAsync(command.BookingId, cancellationToken);
        if (booking is null)
        {
            return Result<BookingDetailResponse>.Failure(new Error("marketplace.booking.missing", "The requested booking could not be found."));
        }

        var ownerValidation = BookingHandlerSupport.ValidateCustomerOwnership(command.Customer, booking);
        if (ownerValidation.IsFailure)
        {
            return Result<BookingDetailResponse>.Failure(ownerValidation.Error!);
        }

        var idempotencyKey = BookingHandlerSupport.NormalizeActionIdempotencyKey(command.IdempotencyKey, "customer-reschedule-decline", booking.Id);
        var existingAction = await bookingActionRepository.GetByBookingActionAndIdempotencyKeyAsync(booking.Id, "CustomerDeclineReschedule", idempotencyKey, cancellationToken);
        if (existingAction is not null || booking.Status is BookingStatus.Confirmed or BookingStatus.AwaitingProviderConfirmation)
        {
            return Result<BookingDetailResponse>.Success(await BookingHandlerSupport.MapBookingDetailAsync(booking, cancellationToken));
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var declineResult = booking.DeclineReschedule(BookingActor.Customer, "Customer declined the proposed reschedule.", utcNow);
        if (declineResult.IsFailure)
        {
            return Result<BookingDetailResponse>.Failure(declineResult.Error!);
        }

        await bookingRepository.SaveAsync(booking, cancellationToken);
        await bookingActionRepository.SaveAsync(new BookingActionRecord(Guid.NewGuid().ToString("N"), booking.Id, "CustomerDeclineReschedule", idempotencyKey, booking.Status.ToString(), utcNow), cancellationToken);
        return Result<BookingDetailResponse>.Success(await BookingHandlerSupport.MapBookingDetailAsync(booking, cancellationToken));
    }
}

public sealed class ListProviderBookingsHandler(IBookingRepository bookingRepository)
{
    public async Task<Result<IReadOnlyList<BookingSummaryResponse>>> HandleAsync(ListProviderBookingsQuery query, CancellationToken cancellationToken)
        => Result<IReadOnlyList<BookingSummaryResponse>>.Success((await bookingRepository.ListForProviderAsync(query.Provider.ProviderProfileId, cancellationToken))
            .OrderBy(item => item.ScheduledWindow.StartsAtUtc)
            .Select(BookingHandlerSupport.MapBookingSummary)
            .ToArray());
}

public sealed class GetProviderBookingDetailHandler(IBookingRepository bookingRepository)
{
    public async Task<Result<BookingDetailResponse>> HandleAsync(GetProviderBookingDetailQuery query, CancellationToken cancellationToken)
    {
        var booking = await bookingRepository.GetByIdAsync(query.BookingId, cancellationToken);
        if (booking is null)
        {
            return Result<BookingDetailResponse>.Failure(new Error("marketplace.booking.missing", "The requested booking could not be found."));
        }

        var ownerValidation = BookingHandlerSupport.ValidateProviderOwnership(query.Provider.ProviderProfileId, booking);
        if (ownerValidation.IsFailure)
        {
            return Result<BookingDetailResponse>.Failure(ownerValidation.Error!);
        }

        return Result<BookingDetailResponse>.Success(await BookingHandlerSupport.MapBookingDetailAsync(booking, cancellationToken));
    }
}

public sealed class AcceptProviderBookingHandler(
    IBookingRepository bookingRepository,
    IBookingActionRepository bookingActionRepository,
    TimeProvider timeProvider)
{
    public async Task<Result<BookingDetailResponse>> HandleAsync(AcceptProviderBookingCommand command, CancellationToken cancellationToken)
    {
        var booking = await bookingRepository.GetByIdAsync(command.BookingId, cancellationToken);
        if (booking is null)
        {
            return Result<BookingDetailResponse>.Failure(new Error("marketplace.booking.missing", "The requested booking could not be found."));
        }

        var ownerValidation = BookingHandlerSupport.ValidateProviderOwnership(command.Provider.ProviderProfileId, booking);
        if (ownerValidation.IsFailure)
        {
            return Result<BookingDetailResponse>.Failure(ownerValidation.Error!);
        }

        var idempotencyKey = BookingHandlerSupport.NormalizeActionIdempotencyKey(command.Request.IdempotencyKey, "provider-booking-accept", booking.Id);
        var existingAction = await bookingActionRepository.GetByBookingActionAndIdempotencyKeyAsync(booking.Id, "ProviderAccept", idempotencyKey, cancellationToken);
        if (existingAction is not null || booking.Status == BookingStatus.Confirmed)
        {
            return Result<BookingDetailResponse>.Success(await BookingHandlerSupport.MapBookingDetailAsync(booking, cancellationToken));
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var acceptResult = booking.AcceptByProvider(command.Request.Notes, utcNow);
        if (acceptResult.IsFailure)
        {
            return Result<BookingDetailResponse>.Failure(acceptResult.Error!);
        }

        await bookingRepository.SaveAsync(booking, cancellationToken);
        await bookingActionRepository.SaveAsync(new BookingActionRecord(Guid.NewGuid().ToString("N"), booking.Id, "ProviderAccept", idempotencyKey, booking.Status.ToString(), utcNow), cancellationToken);
        return Result<BookingDetailResponse>.Success(await BookingHandlerSupport.MapBookingDetailAsync(booking, cancellationToken));
    }
}

public sealed class RejectProviderBookingHandler(
    IBookingRepository bookingRepository,
    IBookingActionRepository bookingActionRepository,
    TimeProvider timeProvider)
{
    public async Task<Result<BookingDetailResponse>> HandleAsync(RejectProviderBookingCommand command, CancellationToken cancellationToken)
    {
        var booking = await bookingRepository.GetByIdAsync(command.BookingId, cancellationToken);
        if (booking is null)
        {
            return Result<BookingDetailResponse>.Failure(new Error("marketplace.booking.missing", "The requested booking could not be found."));
        }

        var ownerValidation = BookingHandlerSupport.ValidateProviderOwnership(command.Provider.ProviderProfileId, booking);
        if (ownerValidation.IsFailure)
        {
            return Result<BookingDetailResponse>.Failure(ownerValidation.Error!);
        }

        var idempotencyKey = BookingHandlerSupport.NormalizeActionIdempotencyKey(command.Request.IdempotencyKey, "provider-booking-reject", booking.Id);
        var existingAction = await bookingActionRepository.GetByBookingActionAndIdempotencyKeyAsync(booking.Id, "ProviderReject", idempotencyKey, cancellationToken);
        if (existingAction is not null || booking.Status == BookingStatus.Cancelled)
        {
            return Result<BookingDetailResponse>.Success(await BookingHandlerSupport.MapBookingDetailAsync(booking, cancellationToken));
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var rejectResult = booking.RejectByProvider(command.Request.Reason, utcNow);
        if (rejectResult.IsFailure)
        {
            return Result<BookingDetailResponse>.Failure(rejectResult.Error!);
        }

        await bookingRepository.SaveAsync(booking, cancellationToken);
        await bookingActionRepository.SaveAsync(new BookingActionRecord(Guid.NewGuid().ToString("N"), booking.Id, "ProviderReject", idempotencyKey, booking.Status.ToString(), utcNow), cancellationToken);
        return Result<BookingDetailResponse>.Success(await BookingHandlerSupport.MapBookingDetailAsync(booking, cancellationToken));
    }
}

public sealed class RequestProviderBookingRescheduleHandler(
    IBookingRepository bookingRepository,
    IBookingActionRepository bookingActionRepository,
    TimeProvider timeProvider)
{
    public async Task<Result<BookingDetailResponse>> HandleAsync(RequestProviderBookingRescheduleCommand command, CancellationToken cancellationToken)
    {
        var booking = await bookingRepository.GetByIdAsync(command.BookingId, cancellationToken);
        if (booking is null)
        {
            return Result<BookingDetailResponse>.Failure(new Error("marketplace.booking.missing", "The requested booking could not be found."));
        }

        var ownerValidation = BookingHandlerSupport.ValidateProviderOwnership(command.ProviderAvailability.ProviderId, booking);
        if (ownerValidation.IsFailure)
        {
            return Result<BookingDetailResponse>.Failure(ownerValidation.Error!);
        }

        var proposedWindowResult = BookingHandlerSupport.CreateUtcRange(
            command.Request.RequestedStartsAtUtc,
            command.Request.RequestedEndsAtUtc,
            "marketplace.booking.reschedule_invalid",
            "The requested reschedule window must use UTC timestamps.");
        if (proposedWindowResult.IsFailure)
        {
            return Result<BookingDetailResponse>.Failure(proposedWindowResult.Error!);
        }

        var proposedWindow = proposedWindowResult.Value!;
        var scheduleValidation = await BookingHandlerSupport.ValidateProviderScheduleAsync(command.ProviderAvailability, bookingRepository, proposedWindow, booking.Id, cancellationToken);
        if (scheduleValidation.IsFailure)
        {
            return Result<BookingDetailResponse>.Failure(scheduleValidation.Error!);
        }

        var idempotencyKey = BookingHandlerSupport.NormalizeActionIdempotencyKey(command.Request.IdempotencyKey, "provider-reschedule", booking.Id);
        var existingAction = await bookingActionRepository.GetByBookingActionAndIdempotencyKeyAsync(booking.Id, "ProviderReschedule", idempotencyKey, cancellationToken);
        if (existingAction is not null || booking.Status == BookingStatus.ReschedulePending)
        {
            return Result<BookingDetailResponse>.Success(await BookingHandlerSupport.MapBookingDetailAsync(booking, cancellationToken));
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var rescheduleResult = booking.ProposeReschedule(BookingActor.Provider, proposedWindow, command.Request.Note, utcNow);
        if (rescheduleResult.IsFailure)
        {
            return Result<BookingDetailResponse>.Failure(rescheduleResult.Error!);
        }

        await bookingRepository.SaveAsync(booking, cancellationToken);
        await bookingActionRepository.SaveAsync(new BookingActionRecord(Guid.NewGuid().ToString("N"), booking.Id, "ProviderReschedule", idempotencyKey, booking.Status.ToString(), utcNow), cancellationToken);
        return Result<BookingDetailResponse>.Success(await BookingHandlerSupport.MapBookingDetailAsync(booking, cancellationToken));
    }
}

public sealed class AcceptProviderBookingRescheduleHandler(
    IBookingRepository bookingRepository,
    IBookingActionRepository bookingActionRepository,
    TimeProvider timeProvider)
{
    public async Task<Result<BookingDetailResponse>> HandleAsync(AcceptProviderBookingRescheduleCommand command, CancellationToken cancellationToken)
    {
        var booking = await bookingRepository.GetByIdAsync(command.BookingId, cancellationToken);
        if (booking is null)
        {
            return Result<BookingDetailResponse>.Failure(new Error("marketplace.booking.missing", "The requested booking could not be found."));
        }

        var ownerValidation = BookingHandlerSupport.ValidateProviderOwnership(command.ProviderAvailability.ProviderId, booking);
        if (ownerValidation.IsFailure)
        {
            return Result<BookingDetailResponse>.Failure(ownerValidation.Error!);
        }

        var idempotencyKey = BookingHandlerSupport.NormalizeActionIdempotencyKey(command.IdempotencyKey, "provider-reschedule-accept", booking.Id);
        var existingAction = await bookingActionRepository.GetByBookingActionAndIdempotencyKeyAsync(booking.Id, "ProviderAcceptReschedule", idempotencyKey, cancellationToken);
        if (existingAction is not null || booking.Status is BookingStatus.Confirmed or BookingStatus.AwaitingProviderConfirmation)
        {
            return Result<BookingDetailResponse>.Success(await BookingHandlerSupport.MapBookingDetailAsync(booking, cancellationToken));
        }

        if (booking.ActiveRescheduleProposal is not null)
        {
            var scheduleValidation = await BookingHandlerSupport.ValidateProviderScheduleAsync(command.ProviderAvailability, bookingRepository, booking.ActiveRescheduleProposal.RequestedWindow, booking.Id, cancellationToken);
            if (scheduleValidation.IsFailure)
            {
                return Result<BookingDetailResponse>.Failure(scheduleValidation.Error!);
            }
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var acceptResult = booking.AcceptReschedule(BookingActor.Provider, utcNow);
        if (acceptResult.IsFailure)
        {
            return Result<BookingDetailResponse>.Failure(acceptResult.Error!);
        }

        await bookingRepository.SaveAsync(booking, cancellationToken);
        await bookingActionRepository.SaveAsync(new BookingActionRecord(Guid.NewGuid().ToString("N"), booking.Id, "ProviderAcceptReschedule", idempotencyKey, booking.Status.ToString(), utcNow), cancellationToken);
        return Result<BookingDetailResponse>.Success(await BookingHandlerSupport.MapBookingDetailAsync(booking, cancellationToken));
    }
}

public sealed class DeclineProviderBookingRescheduleHandler(
    IBookingRepository bookingRepository,
    IBookingActionRepository bookingActionRepository,
    TimeProvider timeProvider)
{
    public async Task<Result<BookingDetailResponse>> HandleAsync(DeclineProviderBookingRescheduleCommand command, CancellationToken cancellationToken)
    {
        var booking = await bookingRepository.GetByIdAsync(command.BookingId, cancellationToken);
        if (booking is null)
        {
            return Result<BookingDetailResponse>.Failure(new Error("marketplace.booking.missing", "The requested booking could not be found."));
        }

        var ownerValidation = BookingHandlerSupport.ValidateProviderOwnership(command.Provider.ProviderProfileId, booking);
        if (ownerValidation.IsFailure)
        {
            return Result<BookingDetailResponse>.Failure(ownerValidation.Error!);
        }

        var idempotencyKey = BookingHandlerSupport.NormalizeActionIdempotencyKey(command.IdempotencyKey, "provider-reschedule-decline", booking.Id);
        var existingAction = await bookingActionRepository.GetByBookingActionAndIdempotencyKeyAsync(booking.Id, "ProviderDeclineReschedule", idempotencyKey, cancellationToken);
        if (existingAction is not null || booking.Status is BookingStatus.Confirmed or BookingStatus.AwaitingProviderConfirmation)
        {
            return Result<BookingDetailResponse>.Success(await BookingHandlerSupport.MapBookingDetailAsync(booking, cancellationToken));
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var declineResult = booking.DeclineReschedule(BookingActor.Provider, "Provider declined the proposed reschedule.", utcNow);
        if (declineResult.IsFailure)
        {
            return Result<BookingDetailResponse>.Failure(declineResult.Error!);
        }

        await bookingRepository.SaveAsync(booking, cancellationToken);
        await bookingActionRepository.SaveAsync(new BookingActionRecord(Guid.NewGuid().ToString("N"), booking.Id, "ProviderDeclineReschedule", idempotencyKey, booking.Status.ToString(), utcNow), cancellationToken);
        return Result<BookingDetailResponse>.Success(await BookingHandlerSupport.MapBookingDetailAsync(booking, cancellationToken));
    }
}

public sealed class StartProviderBookingHandler(
    IBookingRepository bookingRepository,
    IBookingActionRepository bookingActionRepository,
    TimeProvider timeProvider)
{
    public async Task<Result<BookingDetailResponse>> HandleAsync(StartProviderBookingCommand command, CancellationToken cancellationToken)
    {
        var booking = await bookingRepository.GetByIdAsync(command.BookingId, cancellationToken);
        if (booking is null)
        {
            return Result<BookingDetailResponse>.Failure(new Error("marketplace.booking.missing", "The requested booking could not be found."));
        }

        var ownerValidation = BookingHandlerSupport.ValidateProviderOwnership(command.Provider.ProviderProfileId, booking);
        if (ownerValidation.IsFailure)
        {
            return Result<BookingDetailResponse>.Failure(ownerValidation.Error!);
        }

        var idempotencyKey = BookingHandlerSupport.NormalizeActionIdempotencyKey(command.IdempotencyKey, "provider-start", booking.Id);
        var existingAction = await bookingActionRepository.GetByBookingActionAndIdempotencyKeyAsync(booking.Id, "ProviderStart", idempotencyKey, cancellationToken);
        if (existingAction is not null || booking.Status == BookingStatus.InProgress)
        {
            return Result<BookingDetailResponse>.Success(await BookingHandlerSupport.MapBookingDetailAsync(booking, cancellationToken));
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var startResult = booking.StartWork(utcNow);
        if (startResult.IsFailure)
        {
            return Result<BookingDetailResponse>.Failure(startResult.Error!);
        }

        await bookingRepository.SaveAsync(booking, cancellationToken);
        await bookingActionRepository.SaveAsync(new BookingActionRecord(Guid.NewGuid().ToString("N"), booking.Id, "ProviderStart", idempotencyKey, booking.Status.ToString(), utcNow), cancellationToken);
        return Result<BookingDetailResponse>.Success(await BookingHandlerSupport.MapBookingDetailAsync(booking, cancellationToken));
    }
}

public sealed class UploadProviderBookingEvidenceHandler(
    IBookingRepository bookingRepository,
    IBookingActionRepository bookingActionRepository,
    TimeProvider timeProvider)
{
    public async Task<Result<BookingDetailResponse>> HandleAsync(UploadProviderBookingEvidenceCommand command, CancellationToken cancellationToken)
    {
        var booking = await bookingRepository.GetByIdAsync(command.BookingId, cancellationToken);
        if (booking is null)
        {
            return Result<BookingDetailResponse>.Failure(new Error("marketplace.booking.missing", "The requested booking could not be found."));
        }

        var ownerValidation = BookingHandlerSupport.ValidateProviderOwnership(command.Provider.ProviderProfileId, booking);
        if (ownerValidation.IsFailure)
        {
            return Result<BookingDetailResponse>.Failure(ownerValidation.Error!);
        }

        var idempotencyKey = BookingHandlerSupport.NormalizeActionIdempotencyKey(command.Request.IdempotencyKey, "provider-evidence", booking.Id);
        var existingAction = await bookingActionRepository.GetByBookingActionAndIdempotencyKeyAsync(booking.Id, "ProviderEvidence", idempotencyKey, cancellationToken);
        if (existingAction is not null)
        {
            return Result<BookingDetailResponse>.Success(await BookingHandlerSupport.MapBookingDetailAsync(booking, cancellationToken));
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var evidenceResult = booking.AddCompletionEvidence(command.Request.StorageKeys, utcNow);
        if (evidenceResult.IsFailure)
        {
            return Result<BookingDetailResponse>.Failure(evidenceResult.Error!);
        }

        await bookingRepository.SaveAsync(booking, cancellationToken);
        await bookingActionRepository.SaveAsync(new BookingActionRecord(Guid.NewGuid().ToString("N"), booking.Id, "ProviderEvidence", idempotencyKey, booking.Status.ToString(), utcNow), cancellationToken);
        return Result<BookingDetailResponse>.Success(await BookingHandlerSupport.MapBookingDetailAsync(booking, cancellationToken));
    }
}

public sealed class CompleteProviderBookingHandler(
    IBookingRepository bookingRepository,
    IBookingActionRepository bookingActionRepository,
    TimeProvider timeProvider)
{
    public async Task<Result<BookingDetailResponse>> HandleAsync(CompleteProviderBookingCommand command, CancellationToken cancellationToken)
    {
        var booking = await bookingRepository.GetByIdAsync(command.BookingId, cancellationToken);
        if (booking is null)
        {
            return Result<BookingDetailResponse>.Failure(new Error("marketplace.booking.missing", "The requested booking could not be found."));
        }

        var ownerValidation = BookingHandlerSupport.ValidateProviderOwnership(command.Provider.ProviderProfileId, booking);
        if (ownerValidation.IsFailure)
        {
            return Result<BookingDetailResponse>.Failure(ownerValidation.Error!);
        }

        var idempotencyKey = BookingHandlerSupport.NormalizeActionIdempotencyKey(command.Request.IdempotencyKey, "provider-complete", booking.Id);
        var existingAction = await bookingActionRepository.GetByBookingActionAndIdempotencyKeyAsync(booking.Id, "ProviderComplete", idempotencyKey, cancellationToken);
        if (existingAction is not null || booking.Status == BookingStatus.Completed)
        {
            return Result<BookingDetailResponse>.Success(await BookingHandlerSupport.MapBookingDetailAsync(booking, cancellationToken));
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var completeResult = booking.CompleteWork(command.Request.CompletionSummary, command.Request.StorageKeys, utcNow);
        if (completeResult.IsFailure)
        {
            return Result<BookingDetailResponse>.Failure(completeResult.Error!);
        }

        await bookingRepository.SaveAsync(booking, cancellationToken);
        await bookingActionRepository.SaveAsync(new BookingActionRecord(Guid.NewGuid().ToString("N"), booking.Id, "ProviderComplete", idempotencyKey, booking.Status.ToString(), utcNow), cancellationToken);
        return Result<BookingDetailResponse>.Success(await BookingHandlerSupport.MapBookingDetailAsync(booking, cancellationToken));
    }
}

public sealed class ListAdminBookingsHandler(IBookingRepository bookingRepository)
{
    public async Task<Result<IReadOnlyList<BookingSummaryResponse>>> HandleAsync(ListAdminBookingsQuery query, CancellationToken cancellationToken)
    {
        var items = await bookingRepository.ListAllAsync(cancellationToken);
        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            items = items.Where(item => string.Equals(item.Status.ToString(), query.Status.Trim(), StringComparison.OrdinalIgnoreCase)).ToArray();
        }

        return Result<IReadOnlyList<BookingSummaryResponse>>.Success(items.Select(BookingHandlerSupport.MapBookingSummary).ToArray());
    }
}

public sealed class GetAdminBookingDetailHandler(IBookingRepository bookingRepository)
{
    public async Task<Result<BookingDetailResponse>> HandleAsync(GetAdminBookingDetailQuery query, CancellationToken cancellationToken)
    {
        var booking = await bookingRepository.GetByIdAsync(query.BookingId, cancellationToken);
        return booking is null
            ? Result<BookingDetailResponse>.Failure(new Error("marketplace.booking.missing", "The requested booking could not be found."))
            : Result<BookingDetailResponse>.Success(await BookingHandlerSupport.MapBookingDetailAsync(booking, cancellationToken));
    }
}

public sealed class GetProviderBookingScheduleHandler(IBookingRepository bookingRepository)
{
    public async Task<Result<ProviderBookingScheduleResponse>> HandleAsync(GetProviderBookingScheduleQuery query, CancellationToken cancellationToken)
    {
        var scheduledBookings = await bookingRepository.ListForProviderAsync(query.ProviderAvailability.ProviderId, cancellationToken);
        return Result<ProviderBookingScheduleResponse>.Success(new ProviderBookingScheduleResponse(
            query.ProviderAvailability.WeeklyWindows
                .Select(window => new AvailabilityWindowInput(window.DayOfWeek, window.StartsAtLocalTime, window.EndsAtLocalTime))
                .ToArray(),
            query.ProviderAvailability.BlockedPeriods
                .Select(period => new TimeRangeInput(period.StartsAtUtc, period.EndsAtUtc))
                .ToArray(),
            scheduledBookings
                .OrderBy(item => item.ScheduledWindow.StartsAtUtc)
                .Select(BookingHandlerSupport.MapBookingSummary)
                .ToArray()));
    }
}

internal static class BookingHandlerSupport
{
    internal static Result ValidateCustomerOwnership(CustomerBookingActor customer, BookingAggregate booking)
        => string.Equals(customer.CustomerProfileId, booking.CustomerId, StringComparison.OrdinalIgnoreCase)
            ? Result.Success()
            : Result.Failure(new Error("marketplace.booking.forbidden", "This customer cannot access the requested booking."));

    internal static Result ValidateProviderOwnership(string providerId, BookingAggregate booking)
        => string.Equals(providerId, booking.ProviderId, StringComparison.OrdinalIgnoreCase)
            ? Result.Success()
            : Result.Failure(new Error("marketplace.booking.forbidden", "This provider cannot access the requested booking."));

    internal static string NormalizeActionIdempotencyKey(string? requestedKey, string prefix, string bookingIdOrOfferingId)
        => string.IsNullOrWhiteSpace(requestedKey) ? $"{prefix}:{bookingIdOrOfferingId}" : requestedKey.Trim();

    internal static Result<BookingAddressSnapshot> MapAddress(BookingAddressRequest request)
        => BookingAddressSnapshot.Create(request.Line1, request.Line2, request.City, request.Region, request.PostalCode, request.CountryCode, request.AddressType);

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

    internal static Result<BookingPriceSnapshot> CreateInstantPriceSnapshot(InstantBookingOfferingSnapshot document)
    {
        return document.PriceAmount <= 0m
            ? Result<BookingPriceSnapshot>.Failure(new Error("marketplace.booking.instant_price_missing", "Instant booking requires a concrete price snapshot."))
            : BookingPriceSnapshot.Create(new Money(document.PriceAmount, document.Currency), document.PricingModel);
    }

    internal static Result ValidateInstantBookingWindow(InstantBookingOfferingSnapshot offeringDocument, string coverageZoneCode, UtcDateTimeRange scheduledWindow)
    {
        if (!offeringDocument.CoverageZoneCodes.Contains(coverageZoneCode.Trim().ToUpperInvariant(), StringComparer.OrdinalIgnoreCase))
        {
            return Result.Failure(new Error("marketplace.booking.zone_invalid", "The selected service zone is not covered by this offering."));
        }

        if (offeringDocument.AvailableDayOfWeeks.Count > 0 && !offeringDocument.AvailableDayOfWeeks.Contains((int)scheduledWindow.StartsAtUtc.DayOfWeek))
        {
            return Result.Failure(new Error("marketplace.booking.availability_invalid", "The selected booking window does not align with provider working days."));
        }

        return Result.Success();
    }

    internal static async Task<Result> ValidateProviderScheduleAsync(ProviderAvailabilitySnapshot providerAvailability, IBookingRepository bookingRepository, UtcDateTimeRange proposedWindow, string? excludeBookingId, CancellationToken cancellationToken)
    {
        if (providerAvailability.WeeklyWindows.Count > 0
            && !providerAvailability.WeeklyWindows.Any(window =>
                window.DayOfWeek == proposedWindow.StartsAtUtc.DayOfWeek
                && proposedWindow.StartsAtUtc.TimeOfDay >= window.StartsAtLocalTime.ToTimeSpan()
                && proposedWindow.EndsAtUtc.TimeOfDay <= window.EndsAtLocalTime.ToTimeSpan()))
        {
            return Result.Failure(new Error("marketplace.booking.availability_invalid", "The proposed booking window does not align with provider working days."));
        }

        if (providerAvailability.BlockedPeriods.Any(period => period.Overlaps(proposedWindow)))
        {
            return Result.Failure(new Error("marketplace.booking.blocked_period_conflict", "The proposed booking window overlaps a blocked provider period."));
        }

        return await ValidateProviderConflictsAsync(bookingRepository, providerAvailability.ProviderId, proposedWindow, excludeBookingId, cancellationToken);
    }

    internal static async Task<Result> ValidateProviderConflictsAsync(IBookingRepository bookingRepository, string providerId, UtcDateTimeRange proposedWindow, string? excludeBookingId, CancellationToken cancellationToken)
    {
        var conflicts = await bookingRepository.ListProviderConflictsAsync(providerId, proposedWindow, excludeBookingId, cancellationToken);
        return conflicts.Count == 0
            ? Result.Success()
            : Result.Failure(new Error("marketplace.booking.schedule_conflict", "The proposed booking window overlaps an existing provider booking."));
    }

    internal static BookingSummaryResponse MapBookingSummary(BookingAggregate booking)
        => new(
            booking.Id,
            booking.Source.ToString(),
            booking.QuoteId,
            booking.QuoteRequestId,
            booking.OfferingId,
            booking.CategoryId,
            booking.ServiceTitle,
            booking.CustomerId,
            booking.ProviderId,
            booking.ProviderPublicSlug,
            booking.ProviderDisplayName,
            booking.CoverageZoneCode,
            booking.Status.ToString(),
            booking.ScheduledWindow.StartsAtUtc,
            booking.ScheduledWindow.EndsAtUtc,
            booking.PriceSnapshot.Total.Amount,
            booking.PriceSnapshot.Total.Currency,
            booking.VisitRequired,
            booking.CreatedUtc);

    internal static bool CanCustomerSubmitReview(BookingAggregate booking)
        => booking.Status == BookingStatus.Completed;

    internal static Task<BookingDetailResponse> MapBookingDetailAsync(BookingAggregate booking, CancellationToken cancellationToken)
    {
        return Task.FromResult(new BookingDetailResponse(
            booking.Id,
            booking.Source.ToString(),
            booking.QuoteId,
            booking.QuoteRequestId,
            booking.OfferingId,
            booking.CategoryId,
            booking.ServiceTitle,
            booking.CustomerId,
            booking.ProviderId,
            booking.ProviderPublicSlug,
            booking.ProviderDisplayName,
            booking.CoverageZoneCode,
            booking.ScheduledWindow.StartsAtUtc,
            booking.ScheduledWindow.EndsAtUtc,
            booking.ServiceAddress is null ? null : new BookingAddressResponse(booking.ServiceAddress.Line1, booking.ServiceAddress.Line2, booking.ServiceAddress.City, booking.ServiceAddress.Region, booking.ServiceAddress.PostalCode, booking.ServiceAddress.CountryCode, booking.ServiceAddress.AddressType),
            booking.PriceSnapshot.Total.Amount,
            booking.PriceSnapshot.Total.Currency,
            booking.PriceSnapshot.PricingModel,
            booking.VisitRequired,
            booking.CustomerNotes,
            booking.ProviderNotes,
            booking.Status.ToString(),
            booking.CreatedUtc,
            booking.UpdatedUtc,
            booking.ConfirmedUtc,
            booking.StartedUtc,
            booking.CompletedUtc,
            booking.CancelledUtc,
            booking.CancellationReason,
            booking.CompletionSummary,
            booking.CompletionEvidenceStorageKeys.ToArray(),
            booking.ActiveRescheduleProposal is null
                ? null
                : new BookingRescheduleProposalResponse(
                    booking.ActiveRescheduleProposal.RequestedBy.ToString(),
                    booking.ActiveRescheduleProposal.RequestedWindow.StartsAtUtc,
                    booking.ActiveRescheduleProposal.RequestedWindow.EndsAtUtc,
                    booking.ActiveRescheduleProposal.Note,
                    booking.ActiveRescheduleProposal.ReturnStatus.ToString(),
                    booking.ActiveRescheduleProposal.CreatedUtc),
            booking.StatusHistory.Select(item => new BookingStatusHistoryItemResponse(item.Status.ToString(), item.Actor.ToString(), item.Action, item.Note, item.ChangedUtc)).ToArray(),
            new BookingAvailableActionsResponse(
                CanConfirmByCustomer: booking.Status == BookingStatus.PendingCustomerConfirmation,
                CanCancelByCustomer: booking.Status is BookingStatus.PendingCustomerConfirmation or BookingStatus.AwaitingProviderConfirmation or BookingStatus.Confirmed or BookingStatus.ReschedulePending,
                CanRequestCustomerReschedule: booking.Status is BookingStatus.AwaitingProviderConfirmation or BookingStatus.Confirmed,
                CanAcceptCustomerReschedule: booking.Status == BookingStatus.ReschedulePending && booking.ActiveRescheduleProposal?.RequestedBy == BookingActor.Provider,
                CanDeclineCustomerReschedule: booking.Status == BookingStatus.ReschedulePending && booking.ActiveRescheduleProposal?.RequestedBy == BookingActor.Provider,
                CanCreateReview: CanCustomerSubmitReview(booking),
                CanAcceptByProvider: booking.Status == BookingStatus.AwaitingProviderConfirmation,
                CanRejectByProvider: booking.Status == BookingStatus.AwaitingProviderConfirmation,
                CanRequestProviderReschedule: booking.Status is BookingStatus.AwaitingProviderConfirmation or BookingStatus.Confirmed,
                CanAcceptProviderReschedule: booking.Status == BookingStatus.ReschedulePending && booking.ActiveRescheduleProposal?.RequestedBy == BookingActor.Customer,
                CanDeclineProviderReschedule: booking.Status == BookingStatus.ReschedulePending && booking.ActiveRescheduleProposal?.RequestedBy == BookingActor.Customer,
                CanStartByProvider: booking.Status == BookingStatus.Confirmed,
                CanUploadEvidenceByProvider: booking.Status is BookingStatus.Confirmed or BookingStatus.InProgress,
                CanCompleteByProvider: booking.Status == BookingStatus.InProgress)));
    }
}


