using ServiceMarketplace.SharedKernel.Primitives;
using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.Commerce.Domain;

public sealed class SubscriptionPlan
{
    private SubscriptionPlan(string id, string providerId, string? serviceOfferingId, string code, string displayName, BillingInterval interval, Money recurringPrice, SubscriptionPlanStatus status, DateTime createdUtc, DateTime updatedUtc)
    {
        Id = id;
        ProviderId = providerId;
        ServiceOfferingId = serviceOfferingId;
        Code = code;
        DisplayName = displayName;
        Interval = interval;
        RecurringPrice = recurringPrice;
        Status = status;
        CreatedUtc = createdUtc;
        UpdatedUtc = updatedUtc;
    }

    public string Id { get; }
    public string ProviderId { get; }
    public string? ServiceOfferingId { get; }
    public string Code { get; }
    public string DisplayName { get; private set; }
    public BillingInterval Interval { get; private set; }
    public Money RecurringPrice { get; private set; }
    public SubscriptionPlanStatus Status { get; private set; }
    public DateTime CreatedUtc { get; }
    public DateTime UpdatedUtc { get; private set; }

    public static Result<SubscriptionPlan> Create(string id, string providerId, string? serviceOfferingId, string code, string displayName, BillingInterval interval, Money recurringPrice, DateTime createdUtc)
    {
        if (new[] { id, providerId, code, displayName }.Any(string.IsNullOrWhiteSpace))
        {
            return Result<SubscriptionPlan>.Failure(new Error("commerce.subscription_plan.required", "Subscription plan metadata is incomplete."));
        }

        if (createdUtc.Kind != DateTimeKind.Utc)
        {
            return Result<SubscriptionPlan>.Failure(new Error("commerce.subscription_plan.created_utc_required", "Subscription plan timestamps must use UTC."));
        }

        return Result<SubscriptionPlan>.Success(new SubscriptionPlan(id.Trim(), providerId.Trim(), string.IsNullOrWhiteSpace(serviceOfferingId) ? null : serviceOfferingId.Trim(), code.Trim().ToUpperInvariant(), displayName.Trim(), interval, recurringPrice, SubscriptionPlanStatus.Draft, createdUtc, createdUtc));
    }

    public Result Activate(DateTime activatedUtc)
    {
        if (activatedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("commerce.subscription_plan.activate_utc_required", "Subscription plan activation must use UTC."));
        }

        Status = SubscriptionPlanStatus.Active;
        UpdatedUtc = activatedUtc;
        return Result.Success();
    }

    public Result Retire(DateTime retiredUtc)
    {
        if (retiredUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("commerce.subscription_plan.retire_utc_required", "Subscription plan retirement must use UTC."));
        }

        Status = SubscriptionPlanStatus.Retired;
        UpdatedUtc = retiredUtc;
        return Result.Success();
    }
}

public sealed class CustomerSubscription
{
    private CustomerSubscription(string id, string subscriptionPlanId, string customerId, string providerId, CustomerSubscriptionStatus status, DateTime startedUtc, DateTime nextBillingUtc, DateTime updatedUtc, DateTime? cancelledUtc)
    {
        Id = id;
        SubscriptionPlanId = subscriptionPlanId;
        CustomerId = customerId;
        ProviderId = providerId;
        Status = status;
        StartedUtc = startedUtc;
        NextBillingUtc = nextBillingUtc;
        UpdatedUtc = updatedUtc;
        CancelledUtc = cancelledUtc;
    }

    public string Id { get; }
    public string SubscriptionPlanId { get; }
    public string CustomerId { get; }
    public string ProviderId { get; }
    public CustomerSubscriptionStatus Status { get; private set; }
    public DateTime StartedUtc { get; }
    public DateTime NextBillingUtc { get; private set; }
    public DateTime UpdatedUtc { get; private set; }
    public DateTime? CancelledUtc { get; private set; }

    public static Result<CustomerSubscription> Create(string id, string subscriptionPlanId, string customerId, string providerId, DateTime startedUtc, DateTime nextBillingUtc)
    {
        if (new[] { id, subscriptionPlanId, customerId, providerId }.Any(string.IsNullOrWhiteSpace))
        {
            return Result<CustomerSubscription>.Failure(new Error("commerce.customer_subscription.required", "Customer subscription metadata is incomplete."));
        }

        if (startedUtc.Kind != DateTimeKind.Utc || nextBillingUtc.Kind != DateTimeKind.Utc)
        {
            return Result<CustomerSubscription>.Failure(new Error("commerce.customer_subscription.utc_required", "Subscription timestamps must use UTC."));
        }

        if (nextBillingUtc <= startedUtc)
        {
            return Result<CustomerSubscription>.Failure(new Error("commerce.customer_subscription.billing_invalid", "Next billing must be after subscription start."));
        }

        return Result<CustomerSubscription>.Success(new CustomerSubscription(id.Trim(), subscriptionPlanId.Trim(), customerId.Trim(), providerId.Trim(), CustomerSubscriptionStatus.Active, startedUtc, nextBillingUtc, startedUtc, null));
    }

    public Result MarkRenewed(DateTime nextBillingUtc, DateTime renewedUtc)
    {
        if (renewedUtc.Kind != DateTimeKind.Utc || nextBillingUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("commerce.customer_subscription.utc_required", "Subscription renewal timestamps must use UTC."));
        }

        if (nextBillingUtc <= renewedUtc)
        {
            return Result.Failure(new Error("commerce.customer_subscription.billing_invalid", "Next billing must be after renewal."));
        }

        Status = CustomerSubscriptionStatus.Active;
        NextBillingUtc = nextBillingUtc;
        UpdatedUtc = renewedUtc;
        return Result.Success();
    }

    public Result Pause(DateTime pausedUtc)
    {
        if (pausedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("commerce.customer_subscription.pause_utc_required", "Subscription pause operations must use UTC."));
        }

        Status = CustomerSubscriptionStatus.Paused;
        UpdatedUtc = pausedUtc;
        return Result.Success();
    }

    public Result Cancel(DateTime cancelledUtc)
    {
        if (cancelledUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("commerce.customer_subscription.cancel_utc_required", "Subscription cancellations must use UTC."));
        }

        Status = CustomerSubscriptionStatus.Cancelled;
        UpdatedUtc = cancelledUtc;
        CancelledUtc = cancelledUtc;
        return Result.Success();
    }
}

public enum BillingInterval
{
    Weekly = 1,
    Monthly = 2,
    Quarterly = 3,
    Yearly = 4
}

public enum SubscriptionPlanStatus
{
    Draft = 1,
    Active = 2,
    Retired = 3
}

public enum CustomerSubscriptionStatus
{
    PendingActivation = 1,
    Active = 2,
    Paused = 3,
    Cancelled = 4,
    PastDue = 5
}


