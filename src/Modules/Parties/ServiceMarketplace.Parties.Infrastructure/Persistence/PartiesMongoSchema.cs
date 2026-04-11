using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using ServiceMarketplace.Parties.Application.Abstractions;
using ServiceMarketplace.Parties.Domain;
using ServiceMarketplace.SharedKernel.Diagnostics;
using ServiceMarketplace.SharedKernel.Primitives;

namespace ServiceMarketplace.Parties.Infrastructure.Persistence;

public static class PartiesMongoSchema
{
    public static string Users(string prefix) => $"{prefix}_users";
    public static string CustomerProfiles(string prefix) => $"{prefix}_customer_profiles";
    public static string ProviderProfiles(string prefix) => $"{prefix}_provider_profiles";
    public static string UploadedDocuments(string prefix) => $"{prefix}_uploaded_documents";
    public static string CommandIdempotency(string prefix) => $"{prefix}_command_idempotency";
    public static string BootstrapState(string prefix) => $"{prefix}_bootstrap_state";

    public static IReadOnlyCollection<CreateIndexModel<UserDocument>> BuildUserIndexes() =>
    [
        new(Builders<UserDocument>.IndexKeys.Ascending(document => document.NormalizedEmail), new CreateIndexOptions { Unique = true, Name = "ux_parties_users_normalized_email" }),
        new(Builders<UserDocument>.IndexKeys.Ascending(document => document.Status).Descending(document => document.CreatedUtc), new CreateIndexOptions { Name = "ix_parties_users_status_created_utc" })
    ];

    public static IReadOnlyCollection<CreateIndexModel<CustomerProfileDocument>> BuildCustomerProfileIndexes() =>
    [
        new(Builders<CustomerProfileDocument>.IndexKeys.Ascending(document => document.UserId), new CreateIndexOptions { Unique = true, Name = "ux_parties_customer_profiles_user_id" })
    ];

    public static IReadOnlyCollection<CreateIndexModel<ProviderProfileDocument>> BuildProviderProfileIndexes() =>
    [
        new(Builders<ProviderProfileDocument>.IndexKeys.Ascending(document => document.UserId), new CreateIndexOptions { Unique = true, Name = "ux_parties_provider_profiles_user_id" }),
        new(Builders<ProviderProfileDocument>.IndexKeys.Ascending(document => document.PublicSlug), new CreateIndexOptions { Unique = true, Name = "ux_parties_provider_profiles_public_slug" }),
        new(Builders<ProviderProfileDocument>.IndexKeys.Ascending(document => document.IsPubliclyVisible).Ascending("ServiceCategoryCodes").Ascending(document => document.PublicDisplayName), new CreateIndexOptions { Name = "ix_parties_provider_profiles_visibility_category" }),
        new(Builders<ProviderProfileDocument>.IndexKeys.Ascending(document => document.IsPubliclyVisible).Ascending("CoverageZones.ZoneCode").Ascending(document => document.PublicDisplayName), new CreateIndexOptions { Name = "ix_parties_provider_profiles_visibility_zone" }),
        new(Builders<ProviderProfileDocument>.IndexKeys.Ascending(document => document.Verification.Status).Ascending(document => document.Verification.SubmittedUtc).Descending(document => document.UpdatedUtc), new CreateIndexOptions { Name = "ix_parties_provider_profiles_review_queue" }),
        new(Builders<ProviderProfileDocument>.IndexKeys.Ascending(document => document.PayoutReadiness).Ascending(document => document.Verification.Status), new CreateIndexOptions { Name = "ix_parties_provider_profiles_payout_verification" })
    ];

    public static IReadOnlyCollection<CreateIndexModel<UploadedDocumentDocument>> BuildUploadedDocumentIndexes() =>
    [
        new(Builders<UploadedDocumentDocument>.IndexKeys.Ascending(document => document.OwnerPartyId).Ascending(document => document.VerificationStatus).Descending(document => document.UploadedUtc), new CreateIndexOptions { Name = "ix_parties_uploaded_documents_owner_status_uploaded_utc" }),
        new(Builders<UploadedDocumentDocument>.IndexKeys.Ascending(document => document.DocumentType).Ascending(document => document.VerificationStatus).Descending(document => document.UploadedUtc), new CreateIndexOptions { Name = "ix_parties_uploaded_documents_type_status_uploaded_utc" })
    ];

    public static IReadOnlyCollection<CreateIndexModel<PartyCommandIdempotencyDocument>> BuildCommandIdempotencyIndexes() =>
    [
        new(Builders<PartyCommandIdempotencyDocument>.IndexKeys.Ascending(document => document.OperationName).Ascending(document => document.IdempotencyKey), new CreateIndexOptions { Unique = true, Name = "ux_parties_command_idempotency_operation_key" }),
        new(Builders<PartyCommandIdempotencyDocument>.IndexKeys.Ascending(document => document.State).Descending(document => document.UpdatedUtc), new CreateIndexOptions { Name = "ix_parties_command_idempotency_state_updated_utc" })
    ];

    public static CreateIndexModel<ModuleBootstrapStateDocument> BuildBootstrapStateIndex(string prefix) =>
        new(Builders<ModuleBootstrapStateDocument>.IndexKeys.Ascending(document => document.ModuleName), new CreateIndexOptions { Unique = true, Name = $"ux_{prefix}_bootstrap_state_module_name" });
}

public sealed class UserDocument
{
    [BsonId] public string Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string NormalizedEmail { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public UserStatus Status { get; set; }
    public string? SuspensionReason { get; set; }
    public DateTime CreatedUtc { get; set; }
    public DateTime UpdatedUtc { get; set; }
}

public sealed class CustomerProfileDocument
{
    [BsonId] public string Id { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public ContactPreferenceDocument ContactPreference { get; set; } = new();
    public List<AddressDocument> Addresses { get; set; } = [];
    public DateTime CreatedUtc { get; set; }
    public DateTime UpdatedUtc { get; set; }
}

public sealed class ProviderProfileDocument
{
    [BsonId] public string Id { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public ProviderBusinessIdentityDocument BusinessIdentity { get; set; } = new();
    public string PublicSlug { get; set; } = string.Empty;
    public string PublicDisplayName { get; set; } = string.Empty;
    public ProviderPricingBasisDocument PricingBasis { get; set; } = new();
    public ProviderOnboardingStatus OnboardingStatus { get; set; }
    public ProviderVerificationDocument Verification { get; set; } = new();
    public AvailabilityProfileDocument AvailabilityProfile { get; set; } = new();
    public PayoutReadinessStatus PayoutReadiness { get; set; }
    public bool IsPubliclyVisible { get; set; }
    public List<string> ServiceCategoryCodes { get; set; } = [];
    public List<CoverageZoneDocument> CoverageZones { get; set; } = [];
    public List<PortfolioItemDocument> PortfolioItems { get; set; } = [];
    public DateTime CreatedUtc { get; set; }
    public DateTime UpdatedUtc { get; set; }
}

public sealed class UploadedDocumentDocument
{
    [BsonId] public string Id { get; set; } = string.Empty;
    public string OwnerPartyId { get; set; } = string.Empty;
    public string OwnerType { get; set; } = string.Empty;
    public UploadedDocumentType DocumentType { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public string StorageKey { get; set; } = string.Empty;
    public long ContentLengthBytes { get; set; }
    public DocumentVerificationStatus VerificationStatus { get; set; }
    public string? ReviewNotes { get; set; }
    public string? ReviewedByUserId { get; set; }
    public DateTime UploadedUtc { get; set; }
    public DateTime UpdatedUtc { get; set; }
    public DateTime? ReviewedUtc { get; set; }
}

public sealed class PartyCommandIdempotencyDocument
{
    [BsonId] public string Id { get; set; } = string.Empty;
    public string OperationName { get; set; } = string.Empty;
    public string IdempotencyKey { get; set; } = string.Empty;
    public string RequestHash { get; set; } = string.Empty;
    public PartyCommandIdempotencyState State { get; set; }
    public int ResponseStatusCode { get; set; }
    public string ResponsePayload { get; set; } = string.Empty;
    public DateTime CreatedUtc { get; set; }
    public DateTime UpdatedUtc { get; set; }
}

public sealed class ContactPreferenceDocument { public bool EmailEnabled { get; set; } public bool SmsEnabled { get; set; } public bool PushEnabled { get; set; } public string TimeZoneId { get; set; } = "UTC"; }
public sealed class AddressDocument { public string Id { get; set; } = string.Empty; public string Line1 { get; set; } = string.Empty; public string? Line2 { get; set; } public string City { get; set; } = string.Empty; public string Region { get; set; } = string.Empty; public string PostalCode { get; set; } = string.Empty; public string CountryCode { get; set; } = string.Empty; public AddressType AddressType { get; set; } }
public sealed class ProviderBusinessIdentityDocument { public string LegalBusinessName { get; set; } = string.Empty; public string TaxResidenceCountryCode { get; set; } = string.Empty; public string BusinessType { get; set; } = string.Empty; }
public sealed class ProviderPricingBasisDocument { public string PricingModel { get; set; } = "Unspecified"; public decimal? StartingPriceAmount { get; set; } public string? StartingPriceCurrency { get; set; } public string? UnitLabel { get; set; } }
public sealed class ProviderVerificationDocument { public ProviderVerificationStatus Status { get; set; } public DateTime RequestedUtc { get; set; } public DateTime? SubmittedUtc { get; set; } public DateTime? ReviewStartedUtc { get; set; } public DateTime? ReviewedUtc { get; set; } public string? ReviewedByUserId { get; set; } public string? ReviewNotes { get; set; } public List<string> DocumentIds { get; set; } = []; public List<string> InternalRiskNotes { get; set; } = []; }
public sealed class AvailabilityProfileDocument { public List<RecurringAvailabilityWindowDocument> WeeklyWindows { get; set; } = []; public List<UtcDateTimeRangeDocument> BlockedPeriods { get; set; } = []; public DateTime UpdatedUtc { get; set; } }
public sealed class RecurringAvailabilityWindowDocument { public DayOfWeek DayOfWeek { get; set; } public TimeOnly StartsAtLocalTime { get; set; } public TimeOnly EndsAtLocalTime { get; set; } }
public sealed class CoverageZoneDocument { public string ZoneCode { get; set; } = string.Empty; public string DisplayName { get; set; } = string.Empty; public GeoPointDocument Center { get; set; } = new(); public int RadiusKilometers { get; set; } }
public sealed class GeoPointDocument { public decimal Latitude { get; set; } public decimal Longitude { get; set; } }
public sealed class PortfolioItemDocument { public string Id { get; set; } = string.Empty; public string Title { get; set; } = string.Empty; public string Summary { get; set; } = string.Empty; }
public sealed class UtcDateTimeRangeDocument { public DateTime StartsAtUtc { get; set; } public DateTime EndsAtUtc { get; set; } }



