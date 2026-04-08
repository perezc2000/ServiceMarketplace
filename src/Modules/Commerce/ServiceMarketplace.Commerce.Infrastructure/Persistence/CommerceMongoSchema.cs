using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using ServiceMarketplace.Commerce.Domain;
using ServiceMarketplace.SharedKernel.Diagnostics;

namespace ServiceMarketplace.Commerce.Infrastructure.Persistence;

public static class CommerceMongoSchema
{
    public static string SubscriptionPlans(string prefix) => $"{prefix}_subscription_plans";
    public static string CustomerSubscriptions(string prefix) => $"{prefix}_customer_subscriptions";
    public static string PaymentTransactions(string prefix) => $"{prefix}_payment_transactions";
    public static string Payouts(string prefix) => $"{prefix}_payouts";
    public static string Disputes(string prefix) => $"{prefix}_disputes";
    public static string BootstrapState(string prefix) => $"{prefix}_bootstrap_state";

    public static IReadOnlyCollection<CreateIndexModel<SubscriptionPlanDocument>> BuildSubscriptionPlanIndexes() =>
    [
        new CreateIndexModel<SubscriptionPlanDocument>(Builders<SubscriptionPlanDocument>.IndexKeys.Ascending(document => document.ProviderId).Ascending(document => document.Code), new CreateIndexOptions { Unique = true, Name = "ux_commerce_subscription_plans_provider_code" }),
        new CreateIndexModel<SubscriptionPlanDocument>(Builders<SubscriptionPlanDocument>.IndexKeys.Ascending(document => document.ProviderId).Ascending(document => document.Status), new CreateIndexOptions { Name = "ix_commerce_subscription_plans_provider_status" })
    ];

    public static IReadOnlyCollection<CreateIndexModel<CustomerSubscriptionDocument>> BuildCustomerSubscriptionIndexes() =>
    [
        new CreateIndexModel<CustomerSubscriptionDocument>(Builders<CustomerSubscriptionDocument>.IndexKeys.Ascending(document => document.CustomerId).Ascending(document => document.Status).Ascending(document => document.NextBillingUtc), new CreateIndexOptions { Name = "ix_commerce_customer_subscriptions_customer_status_billing_utc" }),
        new CreateIndexModel<CustomerSubscriptionDocument>(Builders<CustomerSubscriptionDocument>.IndexKeys.Ascending(document => document.ProviderId).Ascending(document => document.Status).Ascending(document => document.NextBillingUtc), new CreateIndexOptions { Name = "ix_commerce_customer_subscriptions_provider_status_billing_utc" }),
        new CreateIndexModel<CustomerSubscriptionDocument>(Builders<CustomerSubscriptionDocument>.IndexKeys.Ascending(document => document.Status).Ascending(document => document.NextBillingUtc), new CreateIndexOptions { Name = "ix_commerce_customer_subscriptions_status_billing_utc" })
    ];

    public static IReadOnlyCollection<CreateIndexModel<PaymentTransactionDocument>> BuildPaymentTransactionIndexes() =>
    [
        new CreateIndexModel<PaymentTransactionDocument>(Builders<PaymentTransactionDocument>.IndexKeys.Ascending(document => document.IdempotencyKey), new CreateIndexOptions { Unique = true, Name = "ux_commerce_payment_transactions_idempotency_key" }),
        new CreateIndexModel<PaymentTransactionDocument>(Builders<PaymentTransactionDocument>.IndexKeys.Ascending(document => document.ExternalReference), new CreateIndexOptions { Unique = true, Sparse = true, Name = "ux_commerce_payment_transactions_external_reference" }),
        new CreateIndexModel<PaymentTransactionDocument>(Builders<PaymentTransactionDocument>.IndexKeys.Ascending(document => document.BookingId).Ascending(document => document.Status), new CreateIndexOptions { Sparse = true, Name = "ix_commerce_payment_transactions_booking_status" }),
        new CreateIndexModel<PaymentTransactionDocument>(Builders<PaymentTransactionDocument>.IndexKeys.Ascending(document => document.CustomerSubscriptionId).Ascending(document => document.Status), new CreateIndexOptions { Sparse = true, Name = "ix_commerce_payment_transactions_subscription_status" }),
        new CreateIndexModel<PaymentTransactionDocument>(Builders<PaymentTransactionDocument>.IndexKeys.Ascending(document => document.PayeeProviderId).Ascending(document => document.Status).Descending(document => document.CreatedUtc), new CreateIndexOptions { Name = "ix_commerce_payment_transactions_provider_status_created_utc" })
    ];

    public static IReadOnlyCollection<CreateIndexModel<PayoutDocument>> BuildPayoutIndexes() =>
    [
        new CreateIndexModel<PayoutDocument>(Builders<PayoutDocument>.IndexKeys.Ascending(document => document.ProviderId).Ascending(document => document.Status).Descending(document => document.CreatedUtc), new CreateIndexOptions { Name = "ix_commerce_payouts_provider_status_created_utc" }),
        new CreateIndexModel<PayoutDocument>(Builders<PayoutDocument>.IndexKeys.Ascending(document => document.ExternalReference), new CreateIndexOptions { Sparse = true, Unique = true, Name = "ux_commerce_payouts_external_reference" })
    ];

    public static IReadOnlyCollection<CreateIndexModel<DisputeDocument>> BuildDisputeIndexes() =>
    [
        new CreateIndexModel<DisputeDocument>(Builders<DisputeDocument>.IndexKeys.Ascending(document => document.PaymentTransactionId), new CreateIndexOptions { Unique = true, Name = "ux_commerce_disputes_payment_transaction_id" }),
        new CreateIndexModel<DisputeDocument>(Builders<DisputeDocument>.IndexKeys.Ascending(document => document.Status).Descending(document => document.OpenedUtc), new CreateIndexOptions { Name = "ix_commerce_disputes_status_opened_utc" })
    ];

    public static CreateIndexModel<ModuleBootstrapStateDocument> BuildBootstrapStateIndex(string prefix) => new(Builders<ModuleBootstrapStateDocument>.IndexKeys.Ascending(document => document.ModuleName), new CreateIndexOptions { Unique = true, Name = $"ux_{prefix}_bootstrap_state_module_name" });
}

public sealed class SubscriptionPlanDocument { [BsonId] public string Id { get; set; } = string.Empty; public string ProviderId { get; set; } = string.Empty; public string? ServiceOfferingId { get; set; } public string Code { get; set; } = string.Empty; public string DisplayName { get; set; } = string.Empty; public BillingInterval Interval { get; set; } public MoneyDocument RecurringPrice { get; set; } = new(); public SubscriptionPlanStatus Status { get; set; } public DateTime CreatedUtc { get; set; } public DateTime UpdatedUtc { get; set; } }
public sealed class CustomerSubscriptionDocument { [BsonId] public string Id { get; set; } = string.Empty; public string SubscriptionPlanId { get; set; } = string.Empty; public string CustomerId { get; set; } = string.Empty; public string ProviderId { get; set; } = string.Empty; public CustomerSubscriptionStatus Status { get; set; } public DateTime StartedUtc { get; set; } public DateTime NextBillingUtc { get; set; } public DateTime UpdatedUtc { get; set; } public DateTime? CancelledUtc { get; set; } }
public sealed class PaymentTransactionDocument { [BsonId] public string Id { get; set; } = string.Empty; public string PayerCustomerId { get; set; } = string.Empty; public string PayeeProviderId { get; set; } = string.Empty; public string? BookingId { get; set; } public string? CustomerSubscriptionId { get; set; } public string IdempotencyKey { get; set; } = string.Empty; public string? ExternalReference { get; set; } public MoneyDocument GrossAmount { get; set; } = new(); public MoneyDocument PlatformFee { get; set; } = new(); public PaymentTransactionStatus Status { get; set; } public DateTime CreatedUtc { get; set; } public DateTime UpdatedUtc { get; set; } public DateTime? AuthorizedUtc { get; set; } public DateTime? CapturedUtc { get; set; } public DateTime? RefundedUtc { get; set; } }
public sealed class PayoutDocument { [BsonId] public string Id { get; set; } = string.Empty; public string ProviderId { get; set; } = string.Empty; public MoneyDocument Amount { get; set; } = new(); public List<string> PaymentTransactionIds { get; set; } = []; public PayoutStatus Status { get; set; } public string? ExternalReference { get; set; } public DateTime CreatedUtc { get; set; } public DateTime UpdatedUtc { get; set; } public DateTime? CompletedUtc { get; set; } }
public sealed class DisputeDocument { [BsonId] public string Id { get; set; } = string.Empty; public string PaymentTransactionId { get; set; } = string.Empty; public string ReasonCode { get; set; } = string.Empty; public string OpenedByPartyId { get; set; } = string.Empty; public DisputeStatus Status { get; set; } public DateTime OpenedUtc { get; set; } public DateTime UpdatedUtc { get; set; } public DateTime? ResolvedUtc { get; set; } }
public sealed class MoneyDocument { public decimal Amount { get; set; } public string Currency { get; set; } = "USD"; }
