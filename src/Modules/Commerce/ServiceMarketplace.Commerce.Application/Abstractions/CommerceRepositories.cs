using ServiceMarketplace.Commerce.Domain;

namespace ServiceMarketplace.Commerce.Application.Abstractions;

public sealed record PaymentTransactionLookup(
    string? BookingId,
    string? CustomerSubscriptionId,
    PaymentTransactionStatus? Status,
    string? ExternalReference);

public interface ISubscriptionPlanRepository
{
    Task<SubscriptionPlan?> GetByIdAsync(string planId, CancellationToken cancellationToken);
    Task<IReadOnlyList<SubscriptionPlan>> ListActiveByProviderAsync(string providerId, CancellationToken cancellationToken);
    Task SaveAsync(SubscriptionPlan subscriptionPlan, CancellationToken cancellationToken);
}

public interface ICustomerSubscriptionRepository
{
    Task<CustomerSubscription?> GetByIdAsync(string subscriptionId, CancellationToken cancellationToken);
    Task<IReadOnlyList<CustomerSubscription>> ListActiveByCustomerAsync(string customerId, CancellationToken cancellationToken);
    Task<IReadOnlyList<CustomerSubscription>> ListDueForRenewalAsync(DateTime dueBeforeUtc, CancellationToken cancellationToken);
    Task SaveAsync(CustomerSubscription subscription, CancellationToken cancellationToken);
}

public interface IPaymentTransactionRepository
{
    Task<PaymentTransaction?> GetByIdAsync(string paymentTransactionId, CancellationToken cancellationToken);
    Task<PaymentTransaction?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken);
    Task<IReadOnlyList<PaymentTransaction>> SearchAsync(PaymentTransactionLookup lookup, CancellationToken cancellationToken);
    Task SaveAsync(PaymentTransaction paymentTransaction, CancellationToken cancellationToken);
}

public interface IPayoutRepository
{
    Task<Payout?> GetByIdAsync(string payoutId, CancellationToken cancellationToken);
    Task<IReadOnlyList<Payout>> ListPendingByProviderAsync(string providerId, CancellationToken cancellationToken);
    Task SaveAsync(Payout payout, CancellationToken cancellationToken);
}

public interface IDisputeRepository
{
    Task<Dispute?> GetByIdAsync(string disputeId, CancellationToken cancellationToken);
    Task<Dispute?> GetByPaymentTransactionIdAsync(string paymentTransactionId, CancellationToken cancellationToken);
    Task SaveAsync(Dispute dispute, CancellationToken cancellationToken);
}
