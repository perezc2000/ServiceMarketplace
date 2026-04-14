using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using ServiceMarketplace.Booking.Domain;
using ServiceMarketplace.SharedKernel.Diagnostics;
using ServiceMarketplace.SharedKernel.Primitives;

namespace ServiceMarketplace.Booking.Infrastructure.Persistence;

public static class BookingMongoSchema
{
    public static string Bookings(string prefix) => $"{prefix}_bookings";
    public static string BookingActions(string prefix) => $"{prefix}_booking_actions";
    public static string BootstrapState(string prefix) => $"{prefix}_bootstrap_state";

    public static IReadOnlyCollection<CreateIndexModel<BookingDocument>> BuildBookingIndexes() =>
    [
        new CreateIndexModel<BookingDocument>(
            Builders<BookingDocument>.IndexKeys.Ascending(document => document.QuoteId),
            new CreateIndexOptions<BookingDocument>
            {
                Unique = true,
                Name = "ux_booking_bookings_quote_id",
                PartialFilterExpression = new BsonDocument("QuoteId", new BsonDocument("$type", "string"))
            }),
        new CreateIndexModel<BookingDocument>(
            Builders<BookingDocument>.IndexKeys.Ascending(document => document.IdempotencyKey),
            new CreateIndexOptions<BookingDocument>
            {
                Unique = true,
                Name = "ux_booking_bookings_idempotency_key",
                PartialFilterExpression = new BsonDocument("IdempotencyKey", new BsonDocument("$type", "string"))
            }),
        new CreateIndexModel<BookingDocument>(Builders<BookingDocument>.IndexKeys.Ascending(document => document.CustomerId).Ascending(document => document.Status).Ascending("ScheduledWindow.StartsAtUtc"), new CreateIndexOptions { Name = "ix_booking_bookings_customer_status_window_start" }),
        new CreateIndexModel<BookingDocument>(Builders<BookingDocument>.IndexKeys.Ascending(document => document.ProviderId).Ascending(document => document.Status).Ascending("ScheduledWindow.StartsAtUtc"), new CreateIndexOptions { Name = "ix_booking_bookings_provider_status_window_start" }),
        new CreateIndexModel<BookingDocument>(Builders<BookingDocument>.IndexKeys.Ascending(document => document.ProviderId).Ascending("ScheduledWindow.StartsAtUtc").Ascending("ScheduledWindow.EndsAtUtc"), new CreateIndexOptions { Name = "ix_booking_bookings_provider_window" }),
        new CreateIndexModel<BookingDocument>(Builders<BookingDocument>.IndexKeys.Ascending(document => document.OfferingId).Ascending(document => document.Status), new CreateIndexOptions { Name = "ix_booking_bookings_offering_status" })
    ];

    public static IReadOnlyCollection<CreateIndexModel<BookingActionDocument>> BuildBookingActionIndexes() =>
    [
        new CreateIndexModel<BookingActionDocument>(Builders<BookingActionDocument>.IndexKeys.Ascending(document => document.BookingId).Ascending(document => document.ActionName).Ascending(document => document.IdempotencyKey), new CreateIndexOptions { Unique = true, Name = "ux_booking_actions_booking_action_idempotency" }),
        new CreateIndexModel<BookingActionDocument>(Builders<BookingActionDocument>.IndexKeys.Ascending(document => document.BookingId).Descending(document => document.CreatedUtc), new CreateIndexOptions { Name = "ix_booking_actions_booking_created_utc" })
    ];

    public static CreateIndexModel<ModuleBootstrapStateDocument> BuildBootstrapStateIndex(string prefix) =>
        new(Builders<ModuleBootstrapStateDocument>.IndexKeys.Ascending(document => document.ModuleName), new CreateIndexOptions { Unique = true, Name = $"ux_{prefix}_bootstrap_state_module_name" });
}

public sealed class BookingDocument { [BsonId] public string Id { get; set; } = string.Empty; public BookingSource Source { get; set; } public string? QuoteId { get; set; } public string? QuoteRequestId { get; set; } public string? OfferingId { get; set; } public string CategoryId { get; set; } = string.Empty; public string ServiceTitle { get; set; } = string.Empty; public string CustomerId { get; set; } = string.Empty; public string CustomerUserId { get; set; } = string.Empty; public string ProviderId { get; set; } = string.Empty; public string ProviderUserId { get; set; } = string.Empty; public string ProviderPublicSlug { get; set; } = string.Empty; public string ProviderDisplayName { get; set; } = string.Empty; public string CoverageZoneCode { get; set; } = string.Empty; public UtcDateTimeRangeDocument ScheduledWindow { get; set; } = new(); public BookingAddressSnapshotDocument? ServiceAddress { get; set; } public BookingPriceSnapshotDocument PriceSnapshot { get; set; } = new(); public bool VisitRequired { get; set; } public string CustomerNotes { get; set; } = string.Empty; public string ProviderNotes { get; set; } = string.Empty; public BookingStatus Status { get; set; } public List<BookingStatusHistoryEntryDocument> StatusHistory { get; set; } = []; public BookingRescheduleProposalDocument? ActiveRescheduleProposal { get; set; } public List<string> CompletionEvidenceStorageKeys { get; set; } = []; public string? CompletionSummary { get; set; } public string? CancellationReason { get; set; } public DateTime CreatedUtc { get; set; } public DateTime UpdatedUtc { get; set; } public DateTime? ConfirmedUtc { get; set; } public DateTime? StartedUtc { get; set; } public DateTime? CompletedUtc { get; set; } public DateTime? CancelledUtc { get; set; } public string? IdempotencyKey { get; set; } }
public sealed class BookingActionDocument { [BsonId] public string Id { get; set; } = string.Empty; public string BookingId { get; set; } = string.Empty; public string ActionName { get; set; } = string.Empty; public string IdempotencyKey { get; set; } = string.Empty; public string ResultingStatus { get; set; } = string.Empty; public DateTime CreatedUtc { get; set; } }
public sealed class BookingAddressSnapshotDocument { public string Line1 { get; set; } = string.Empty; public string? Line2 { get; set; } public string City { get; set; } = string.Empty; public string Region { get; set; } = string.Empty; public string PostalCode { get; set; } = string.Empty; public string CountryCode { get; set; } = string.Empty; public string AddressType { get; set; } = string.Empty; }
public sealed class BookingPriceSnapshotDocument { public MoneyDocument Total { get; set; } = new(); public string PricingModel { get; set; } = string.Empty; }
public sealed class BookingStatusHistoryEntryDocument { public BookingStatus Status { get; set; } public BookingActor Actor { get; set; } public string Action { get; set; } = string.Empty; public string? Note { get; set; } public DateTime ChangedUtc { get; set; } }
public sealed class BookingRescheduleProposalDocument { public BookingActor RequestedBy { get; set; } public UtcDateTimeRangeDocument RequestedWindow { get; set; } = new(); public string? Note { get; set; } public BookingStatus ReturnStatus { get; set; } public DateTime CreatedUtc { get; set; } }
public sealed class MoneyDocument { public decimal Amount { get; set; } public string Currency { get; set; } = "USD"; }
public sealed class UtcDateTimeRangeDocument { public DateTime StartsAtUtc { get; set; } public DateTime EndsAtUtc { get; set; } }
