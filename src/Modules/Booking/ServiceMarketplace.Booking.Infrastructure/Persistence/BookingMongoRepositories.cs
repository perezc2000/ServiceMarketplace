using Microsoft.Extensions.Options;
using MongoDB.Driver;
using ServiceMarketplace.Booking.Application.Abstractions;
using ServiceMarketplace.Booking.Domain;
using ServiceMarketplace.SharedKernel.Configuration;
using ServiceMarketplace.SharedKernel.Primitives;
using BookingAggregate = ServiceMarketplace.Booking.Domain.Booking;

namespace ServiceMarketplace.Booking.Infrastructure.Persistence;

public sealed class MongoBookingRepository(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : IBookingRepository
{
    private IMongoCollection<BookingDocument> Collection => database.GetCollection<BookingDocument>(BookingMongoSchema.Bookings(mongoOptions.Value.CollectionPrefix));

    public async Task<BookingAggregate?> GetByIdAsync(string bookingId, CancellationToken cancellationToken)
        => MapOrDefault(await Collection.Find(document => document.Id == bookingId).FirstOrDefaultAsync(cancellationToken));

    public async Task<BookingAggregate?> GetByQuoteIdAsync(string quoteId, CancellationToken cancellationToken)
        => MapOrDefault(await Collection.Find(document => document.QuoteId == quoteId).FirstOrDefaultAsync(cancellationToken));

    public async Task<BookingAggregate?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken)
        => MapOrDefault(await Collection.Find(document => document.IdempotencyKey == idempotencyKey).FirstOrDefaultAsync(cancellationToken));

    public async Task<IReadOnlyList<BookingAggregate>> ListForCustomerAsync(string customerId, CancellationToken cancellationToken)
        => (await Collection.Find(document => document.CustomerId == customerId).SortByDescending(document => document.CreatedUtc).ToListAsync(cancellationToken)).Select(Map).ToList();

    public async Task<IReadOnlyList<BookingAggregate>> ListForProviderAsync(string providerId, CancellationToken cancellationToken)
        => (await Collection.Find(document => document.ProviderId == providerId).SortBy(document => document.ScheduledWindow.StartsAtUtc).ToListAsync(cancellationToken)).Select(Map).ToList();

    public async Task<IReadOnlyList<BookingAggregate>> ListAllAsync(CancellationToken cancellationToken)
        => (await Collection.Find(FilterDefinition<BookingDocument>.Empty).SortByDescending(document => document.CreatedUtc).ToListAsync(cancellationToken)).Select(Map).ToList();

    public async Task<IReadOnlyList<BookingAggregate>> ListProviderConflictsAsync(string providerId, UtcDateTimeRange scheduledWindow, string? excludeBookingId, CancellationToken cancellationToken)
        => (await Collection.Find(document =>
                document.ProviderId == providerId
                && document.Id != excludeBookingId
                && document.Status != BookingStatus.Cancelled
                && document.Status != BookingStatus.Completed
                && document.ScheduledWindow.StartsAtUtc < scheduledWindow.EndsAtUtc
                && document.ScheduledWindow.EndsAtUtc > scheduledWindow.StartsAtUtc)
            .ToListAsync(cancellationToken))
            .Select(Map)
            .ToList();

    public Task SaveAsync(BookingAggregate booking, CancellationToken cancellationToken)
        => Collection.ReplaceOneAsync(document => document.Id == booking.Id, Map(booking), new ReplaceOptions { IsUpsert = true }, cancellationToken);

    private static BookingAggregate? MapOrDefault(BookingDocument? document) => document is null ? null : Map(document);

    private static BookingAggregate Map(BookingDocument document)
        => BookingAggregate.Rehydrate(
            document.Id,
            document.Source,
            document.QuoteId,
            document.QuoteRequestId,
            document.OfferingId,
            document.CategoryId,
            document.ServiceTitle,
            document.CustomerId,
            document.CustomerUserId,
            document.ProviderId,
            document.ProviderUserId,
            document.ProviderPublicSlug,
            document.ProviderDisplayName,
            document.CoverageZoneCode,
            new UtcDateTimeRange(EnsureUtc(document.ScheduledWindow.StartsAtUtc), EnsureUtc(document.ScheduledWindow.EndsAtUtc)),
            document.ServiceAddress is null ? null : BookingAddressSnapshot.Create(document.ServiceAddress.Line1, document.ServiceAddress.Line2, document.ServiceAddress.City, document.ServiceAddress.Region, document.ServiceAddress.PostalCode, document.ServiceAddress.CountryCode, document.ServiceAddress.AddressType).Value,
            BookingPriceSnapshot.Create(new Money(document.PriceSnapshot.Total.Amount, document.PriceSnapshot.Total.Currency), document.PriceSnapshot.PricingModel).Value!,
            document.VisitRequired,
            document.CustomerNotes,
            document.ProviderNotes,
            document.Status,
            document.StatusHistory.Select(item => new BookingStatusHistoryEntry(item.Status, item.Actor, item.Action, item.Note, EnsureUtc(item.ChangedUtc))),
            document.ActiveRescheduleProposal is null ? null : new BookingRescheduleProposal(document.ActiveRescheduleProposal.RequestedBy, new UtcDateTimeRange(EnsureUtc(document.ActiveRescheduleProposal.RequestedWindow.StartsAtUtc), EnsureUtc(document.ActiveRescheduleProposal.RequestedWindow.EndsAtUtc)), document.ActiveRescheduleProposal.Note, document.ActiveRescheduleProposal.ReturnStatus, EnsureUtc(document.ActiveRescheduleProposal.CreatedUtc)),
            document.CompletionEvidenceStorageKeys,
            document.CompletionSummary,
            document.CancellationReason,
            EnsureUtc(document.CreatedUtc),
            EnsureUtc(document.UpdatedUtc),
            document.ConfirmedUtc is null ? null : EnsureUtc(document.ConfirmedUtc.Value),
            document.StartedUtc is null ? null : EnsureUtc(document.StartedUtc.Value),
            document.CompletedUtc is null ? null : EnsureUtc(document.CompletedUtc.Value),
            document.CancelledUtc is null ? null : EnsureUtc(document.CancelledUtc.Value),
            document.IdempotencyKey).Value!;

    private static BookingDocument Map(BookingAggregate booking)
        => new()
        {
            Id = booking.Id,
            Source = booking.Source,
            QuoteId = booking.QuoteId,
            QuoteRequestId = booking.QuoteRequestId,
            OfferingId = booking.OfferingId,
            CategoryId = booking.CategoryId,
            ServiceTitle = booking.ServiceTitle,
            CustomerId = booking.CustomerId,
            CustomerUserId = booking.CustomerUserId,
            ProviderId = booking.ProviderId,
            ProviderUserId = booking.ProviderUserId,
            ProviderPublicSlug = booking.ProviderPublicSlug,
            ProviderDisplayName = booking.ProviderDisplayName,
            CoverageZoneCode = booking.CoverageZoneCode,
            ScheduledWindow = new UtcDateTimeRangeDocument { StartsAtUtc = EnsureUtc(booking.ScheduledWindow.StartsAtUtc), EndsAtUtc = EnsureUtc(booking.ScheduledWindow.EndsAtUtc) },
            ServiceAddress = booking.ServiceAddress is null ? null : new BookingAddressSnapshotDocument { Line1 = booking.ServiceAddress.Line1, Line2 = booking.ServiceAddress.Line2, City = booking.ServiceAddress.City, Region = booking.ServiceAddress.Region, PostalCode = booking.ServiceAddress.PostalCode, CountryCode = booking.ServiceAddress.CountryCode, AddressType = booking.ServiceAddress.AddressType },
            PriceSnapshot = new BookingPriceSnapshotDocument { Total = new MoneyDocument { Amount = booking.PriceSnapshot.Total.Amount, Currency = booking.PriceSnapshot.Total.Currency }, PricingModel = booking.PriceSnapshot.PricingModel },
            VisitRequired = booking.VisitRequired,
            CustomerNotes = booking.CustomerNotes,
            ProviderNotes = booking.ProviderNotes,
            Status = booking.Status,
            StatusHistory = booking.StatusHistory.Select(item => new BookingStatusHistoryEntryDocument { Status = item.Status, Actor = item.Actor, Action = item.Action, Note = item.Note, ChangedUtc = EnsureUtc(item.ChangedUtc) }).ToList(),
            ActiveRescheduleProposal = booking.ActiveRescheduleProposal is null ? null : new BookingRescheduleProposalDocument { RequestedBy = booking.ActiveRescheduleProposal.RequestedBy, RequestedWindow = new UtcDateTimeRangeDocument { StartsAtUtc = EnsureUtc(booking.ActiveRescheduleProposal.RequestedWindow.StartsAtUtc), EndsAtUtc = EnsureUtc(booking.ActiveRescheduleProposal.RequestedWindow.EndsAtUtc) }, Note = booking.ActiveRescheduleProposal.Note, ReturnStatus = booking.ActiveRescheduleProposal.ReturnStatus, CreatedUtc = EnsureUtc(booking.ActiveRescheduleProposal.CreatedUtc) },
            CompletionEvidenceStorageKeys = booking.CompletionEvidenceStorageKeys.ToList(),
            CompletionSummary = booking.CompletionSummary,
            CancellationReason = booking.CancellationReason,
            CreatedUtc = EnsureUtc(booking.CreatedUtc),
            UpdatedUtc = EnsureUtc(booking.UpdatedUtc),
            ConfirmedUtc = booking.ConfirmedUtc,
            StartedUtc = booking.StartedUtc,
            CompletedUtc = booking.CompletedUtc,
            CancelledUtc = booking.CancelledUtc,
            IdempotencyKey = booking.IdempotencyKey
        };

    private static DateTime EnsureUtc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}

public sealed class MongoBookingActionRepository(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : IBookingActionRepository
{
    private IMongoCollection<BookingActionDocument> Collection => database.GetCollection<BookingActionDocument>(BookingMongoSchema.BookingActions(mongoOptions.Value.CollectionPrefix));

    public async Task<BookingActionRecord?> GetByBookingActionAndIdempotencyKeyAsync(string bookingId, string actionName, string idempotencyKey, CancellationToken cancellationToken)
    {
        var document = await Collection.Find(item => item.BookingId == bookingId && item.ActionName == actionName && item.IdempotencyKey == idempotencyKey).FirstOrDefaultAsync(cancellationToken);
        return document is null ? null : new BookingActionRecord(document.Id, document.BookingId, document.ActionName, document.IdempotencyKey, document.ResultingStatus, EnsureUtc(document.CreatedUtc));
    }

    public Task SaveAsync(BookingActionRecord actionRecord, CancellationToken cancellationToken)
        => Collection.ReplaceOneAsync(document => document.Id == actionRecord.Id, new BookingActionDocument { Id = actionRecord.Id, BookingId = actionRecord.BookingId, ActionName = actionRecord.ActionName, IdempotencyKey = actionRecord.IdempotencyKey, ResultingStatus = actionRecord.ResultingStatus, CreatedUtc = EnsureUtc(actionRecord.CreatedUtc) }, new ReplaceOptions { IsUpsert = true }, cancellationToken);

    private static DateTime EnsureUtc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}
