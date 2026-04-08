using Microsoft.Extensions.Options;
using MongoDB.Driver;
using ServiceMarketplace.Commerce.Application.Abstractions;
using ServiceMarketplace.Commerce.Domain;
using ServiceMarketplace.SharedKernel.Configuration;
using ServiceMarketplace.SharedKernel.Primitives;

namespace ServiceMarketplace.Commerce.Infrastructure.Persistence;

public sealed class MongoSubscriptionPlanRepository(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : ISubscriptionPlanRepository
{
    private IMongoCollection<SubscriptionPlanDocument> Collection => database.GetCollection<SubscriptionPlanDocument>(CommerceMongoSchema.SubscriptionPlans(mongoOptions.Value.CollectionPrefix));
    public async Task<SubscriptionPlan?> GetByIdAsync(string planId, CancellationToken cancellationToken) => MapOrDefault(await Collection.Find(document => document.Id == planId).FirstOrDefaultAsync(cancellationToken));
    public async Task<IReadOnlyList<SubscriptionPlan>> ListActiveByProviderAsync(string providerId, CancellationToken cancellationToken) => (await Collection.Find(document => document.ProviderId == providerId && document.Status == SubscriptionPlanStatus.Active).SortBy(document => document.DisplayName).ToListAsync(cancellationToken)).Select(Map).ToList();
    public Task SaveAsync(SubscriptionPlan subscriptionPlan, CancellationToken cancellationToken) => Collection.ReplaceOneAsync(document => document.Id == subscriptionPlan.Id, Map(subscriptionPlan), new ReplaceOptions { IsUpsert = true }, cancellationToken);
    private static SubscriptionPlan? MapOrDefault(SubscriptionPlanDocument? document) => document is null ? null : Map(document);
    private static SubscriptionPlan Map(SubscriptionPlanDocument document) { var result = SubscriptionPlan.Create(document.Id, document.ProviderId, document.ServiceOfferingId, document.Code, document.DisplayName, document.Interval, Map(document.RecurringPrice), EnsureUtc(document.CreatedUtc)); var plan = result.Value!; if (document.Status == SubscriptionPlanStatus.Active) plan.Activate(EnsureUtc(document.UpdatedUtc)); if (document.Status == SubscriptionPlanStatus.Retired) plan.Retire(EnsureUtc(document.UpdatedUtc)); return plan; }
    private static SubscriptionPlanDocument Map(SubscriptionPlan plan) => new() { Id = plan.Id, ProviderId = plan.ProviderId, ServiceOfferingId = plan.ServiceOfferingId, Code = plan.Code, DisplayName = plan.DisplayName, Interval = plan.Interval, RecurringPrice = Map(plan.RecurringPrice), Status = plan.Status, CreatedUtc = EnsureUtc(plan.CreatedUtc), UpdatedUtc = EnsureUtc(plan.UpdatedUtc) };
    private static Money Map(MoneyDocument money) => new(money.Amount, money.Currency);
    private static MoneyDocument Map(Money money) => new() { Amount = money.Amount, Currency = money.Currency };
    private static DateTime EnsureUtc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}

public sealed class MongoCustomerSubscriptionRepository(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : ICustomerSubscriptionRepository
{
    private IMongoCollection<CustomerSubscriptionDocument> Collection => database.GetCollection<CustomerSubscriptionDocument>(CommerceMongoSchema.CustomerSubscriptions(mongoOptions.Value.CollectionPrefix));
    public async Task<CustomerSubscription?> GetByIdAsync(string subscriptionId, CancellationToken cancellationToken) => MapOrDefault(await Collection.Find(document => document.Id == subscriptionId).FirstOrDefaultAsync(cancellationToken));
    public async Task<IReadOnlyList<CustomerSubscription>> ListActiveByCustomerAsync(string customerId, CancellationToken cancellationToken) => (await Collection.Find(document => document.CustomerId == customerId && document.Status == CustomerSubscriptionStatus.Active).SortBy(document => document.NextBillingUtc).ToListAsync(cancellationToken)).Select(Map).ToList();
    public async Task<IReadOnlyList<CustomerSubscription>> ListDueForRenewalAsync(DateTime dueBeforeUtc, CancellationToken cancellationToken) => (await Collection.Find(document => document.Status == CustomerSubscriptionStatus.Active && document.NextBillingUtc <= EnsureUtc(dueBeforeUtc)).SortBy(document => document.NextBillingUtc).ToListAsync(cancellationToken)).Select(Map).ToList();
    public Task SaveAsync(CustomerSubscription subscription, CancellationToken cancellationToken) => Collection.ReplaceOneAsync(document => document.Id == subscription.Id, Map(subscription), new ReplaceOptions { IsUpsert = true }, cancellationToken);
    private static CustomerSubscription? MapOrDefault(CustomerSubscriptionDocument? document) => document is null ? null : Map(document);
    private static CustomerSubscription Map(CustomerSubscriptionDocument document) { var result = CustomerSubscription.Create(document.Id, document.SubscriptionPlanId, document.CustomerId, document.ProviderId, EnsureUtc(document.StartedUtc), EnsureUtc(document.NextBillingUtc)); var subscription = result.Value!; if (document.Status == CustomerSubscriptionStatus.Paused) subscription.Pause(EnsureUtc(document.UpdatedUtc)); if (document.Status == CustomerSubscriptionStatus.Cancelled && document.CancelledUtc.HasValue) subscription.Cancel(EnsureUtc(document.CancelledUtc.Value)); return subscription; }
    private static CustomerSubscriptionDocument Map(CustomerSubscription subscription) => new() { Id = subscription.Id, SubscriptionPlanId = subscription.SubscriptionPlanId, CustomerId = subscription.CustomerId, ProviderId = subscription.ProviderId, Status = subscription.Status, StartedUtc = EnsureUtc(subscription.StartedUtc), NextBillingUtc = EnsureUtc(subscription.NextBillingUtc), UpdatedUtc = EnsureUtc(subscription.UpdatedUtc), CancelledUtc = subscription.CancelledUtc };
    private static DateTime EnsureUtc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}

public sealed class MongoPaymentTransactionRepository(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : IPaymentTransactionRepository
{
    private IMongoCollection<PaymentTransactionDocument> Collection => database.GetCollection<PaymentTransactionDocument>(CommerceMongoSchema.PaymentTransactions(mongoOptions.Value.CollectionPrefix));
    public async Task<PaymentTransaction?> GetByIdAsync(string paymentTransactionId, CancellationToken cancellationToken) => MapOrDefault(await Collection.Find(document => document.Id == paymentTransactionId).FirstOrDefaultAsync(cancellationToken));
    public async Task<PaymentTransaction?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken) => MapOrDefault(await Collection.Find(document => document.IdempotencyKey == idempotencyKey).FirstOrDefaultAsync(cancellationToken));
    public async Task<IReadOnlyList<PaymentTransaction>> SearchAsync(PaymentTransactionLookup lookup, CancellationToken cancellationToken)
    {
        var builder = Builders<PaymentTransactionDocument>.Filter;
        var filter = builder.Empty;
        if (!string.IsNullOrWhiteSpace(lookup.BookingId)) filter &= builder.Eq(document => document.BookingId, lookup.BookingId);
        if (!string.IsNullOrWhiteSpace(lookup.CustomerSubscriptionId)) filter &= builder.Eq(document => document.CustomerSubscriptionId, lookup.CustomerSubscriptionId);
        if (lookup.Status.HasValue) filter &= builder.Eq(document => document.Status, lookup.Status.Value);
        if (!string.IsNullOrWhiteSpace(lookup.ExternalReference)) filter &= builder.Eq(document => document.ExternalReference, lookup.ExternalReference);
        var documents = await Collection.Find(filter).SortByDescending(document => document.CreatedUtc).ToListAsync(cancellationToken);
        return documents.Select(Map).ToList();
    }
    public Task SaveAsync(PaymentTransaction paymentTransaction, CancellationToken cancellationToken) => Collection.ReplaceOneAsync(document => document.Id == paymentTransaction.Id, Map(paymentTransaction), new ReplaceOptions { IsUpsert = true }, cancellationToken);
    private static PaymentTransaction? MapOrDefault(PaymentTransactionDocument? document) => document is null ? null : Map(document);
    private static PaymentTransaction Map(PaymentTransactionDocument document) { var result = PaymentTransaction.Create(document.Id, document.PayerCustomerId, document.PayeeProviderId, document.BookingId, document.CustomerSubscriptionId, document.IdempotencyKey, document.ExternalReference, Map(document.GrossAmount), Map(document.PlatformFee), EnsureUtc(document.CreatedUtc)); var transaction = result.Value!; if (document.Status == PaymentTransactionStatus.Authorized && document.AuthorizedUtc.HasValue) transaction.Authorize(EnsureUtc(document.AuthorizedUtc.Value)); if (document.Status == PaymentTransactionStatus.Captured && document.CapturedUtc.HasValue) { transaction.Authorize(EnsureUtc(document.AuthorizedUtc ?? document.CreatedUtc)); transaction.Capture(EnsureUtc(document.CapturedUtc.Value)); } if (document.Status == PaymentTransactionStatus.Refunded && document.RefundedUtc.HasValue) { transaction.Authorize(EnsureUtc(document.AuthorizedUtc ?? document.CreatedUtc)); transaction.Capture(EnsureUtc(document.CapturedUtc ?? document.RefundedUtc.Value)); transaction.Refund(EnsureUtc(document.RefundedUtc.Value)); } if (document.Status == PaymentTransactionStatus.Failed) transaction.Fail(EnsureUtc(document.UpdatedUtc)); if (document.Status == PaymentTransactionStatus.Disputed) { transaction.Authorize(EnsureUtc(document.AuthorizedUtc ?? document.CreatedUtc)); transaction.Capture(EnsureUtc(document.CapturedUtc ?? document.UpdatedUtc)); transaction.MarkDisputed(EnsureUtc(document.UpdatedUtc)); } return transaction; }
    private static PaymentTransactionDocument Map(PaymentTransaction transaction) => new() { Id = transaction.Id, PayerCustomerId = transaction.PayerCustomerId, PayeeProviderId = transaction.PayeeProviderId, BookingId = transaction.BookingId, CustomerSubscriptionId = transaction.CustomerSubscriptionId, IdempotencyKey = transaction.IdempotencyKey, ExternalReference = transaction.ExternalReference, GrossAmount = Map(transaction.GrossAmount), PlatformFee = Map(transaction.PlatformFee), Status = transaction.Status, CreatedUtc = EnsureUtc(transaction.CreatedUtc), UpdatedUtc = EnsureUtc(transaction.UpdatedUtc), AuthorizedUtc = transaction.AuthorizedUtc, CapturedUtc = transaction.CapturedUtc, RefundedUtc = transaction.RefundedUtc };
    private static Money Map(MoneyDocument money) => new(money.Amount, money.Currency);
    private static MoneyDocument Map(Money money) => new() { Amount = money.Amount, Currency = money.Currency };
    private static DateTime EnsureUtc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}

public sealed class MongoPayoutRepository(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : IPayoutRepository
{
    private IMongoCollection<PayoutDocument> Collection => database.GetCollection<PayoutDocument>(CommerceMongoSchema.Payouts(mongoOptions.Value.CollectionPrefix));
    public async Task<Payout?> GetByIdAsync(string payoutId, CancellationToken cancellationToken) => MapOrDefault(await Collection.Find(document => document.Id == payoutId).FirstOrDefaultAsync(cancellationToken));
    public async Task<IReadOnlyList<Payout>> ListPendingByProviderAsync(string providerId, CancellationToken cancellationToken) => (await Collection.Find(document => document.ProviderId == providerId && document.Status == PayoutStatus.Pending).SortBy(document => document.CreatedUtc).ToListAsync(cancellationToken)).Select(Map).ToList();
    public Task SaveAsync(Payout payout, CancellationToken cancellationToken) => Collection.ReplaceOneAsync(document => document.Id == payout.Id, Map(payout), new ReplaceOptions { IsUpsert = true }, cancellationToken);
    private static Payout? MapOrDefault(PayoutDocument? document) => document is null ? null : Map(document);
    private static Payout Map(PayoutDocument document) { var result = Payout.Create(document.Id, document.ProviderId, Map(document.Amount), document.PaymentTransactionIds, document.ExternalReference, EnsureUtc(document.CreatedUtc)); var payout = result.Value!; if (document.Status == PayoutStatus.InTransit) payout.MarkInTransit(EnsureUtc(document.UpdatedUtc)); if (document.Status == PayoutStatus.Completed && document.CompletedUtc.HasValue) payout.Complete(EnsureUtc(document.CompletedUtc.Value)); if (document.Status == PayoutStatus.Failed) payout.Fail(EnsureUtc(document.UpdatedUtc)); return payout; }
    private static PayoutDocument Map(Payout payout) => new() { Id = payout.Id, ProviderId = payout.ProviderId, Amount = Map(payout.Amount), PaymentTransactionIds = payout.PaymentTransactionIds.ToList(), Status = payout.Status, ExternalReference = payout.ExternalReference, CreatedUtc = EnsureUtc(payout.CreatedUtc), UpdatedUtc = EnsureUtc(payout.UpdatedUtc), CompletedUtc = payout.CompletedUtc };
    private static Money Map(MoneyDocument money) => new(money.Amount, money.Currency);
    private static MoneyDocument Map(Money money) => new() { Amount = money.Amount, Currency = money.Currency };
    private static DateTime EnsureUtc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}

public sealed class MongoDisputeRepository(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : IDisputeRepository
{
    private IMongoCollection<DisputeDocument> Collection => database.GetCollection<DisputeDocument>(CommerceMongoSchema.Disputes(mongoOptions.Value.CollectionPrefix));
    public async Task<Dispute?> GetByIdAsync(string disputeId, CancellationToken cancellationToken) => MapOrDefault(await Collection.Find(document => document.Id == disputeId).FirstOrDefaultAsync(cancellationToken));
    public async Task<Dispute?> GetByPaymentTransactionIdAsync(string paymentTransactionId, CancellationToken cancellationToken) => MapOrDefault(await Collection.Find(document => document.PaymentTransactionId == paymentTransactionId).FirstOrDefaultAsync(cancellationToken));
    public Task SaveAsync(Dispute dispute, CancellationToken cancellationToken) => Collection.ReplaceOneAsync(document => document.Id == dispute.Id, Map(dispute), new ReplaceOptions { IsUpsert = true }, cancellationToken);
    private static Dispute? MapOrDefault(DisputeDocument? document) => document is null ? null : Map(document);
    private static Dispute Map(DisputeDocument document) { var result = Dispute.Create(document.Id, document.PaymentTransactionId, document.ReasonCode, document.OpenedByPartyId, EnsureUtc(document.OpenedUtc)); var dispute = result.Value!; if (document.Status == DisputeStatus.Resolved && document.ResolvedUtc.HasValue) dispute.Resolve(EnsureUtc(document.ResolvedUtc.Value)); if (document.Status == DisputeStatus.Rejected && document.ResolvedUtc.HasValue) dispute.Reject(EnsureUtc(document.ResolvedUtc.Value)); return dispute; }
    private static DisputeDocument Map(Dispute dispute) => new() { Id = dispute.Id, PaymentTransactionId = dispute.PaymentTransactionId, ReasonCode = dispute.ReasonCode, OpenedByPartyId = dispute.OpenedByPartyId, Status = dispute.Status, OpenedUtc = EnsureUtc(dispute.OpenedUtc), UpdatedUtc = EnsureUtc(dispute.UpdatedUtc), ResolvedUtc = dispute.ResolvedUtc };
    private static DateTime EnsureUtc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}
