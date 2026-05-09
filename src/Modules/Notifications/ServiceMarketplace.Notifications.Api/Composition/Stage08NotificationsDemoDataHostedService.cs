using ServiceMarketplace.Contracts.Notifications;
using ServiceMarketplace.Notifications.Application.UseCases;

namespace ServiceMarketplace.Notifications.Api.Composition;

public sealed class Stage08NotificationsDemoDataHostedService(
    IServiceProvider serviceProvider,
    IConfiguration configuration,
    IHostEnvironment environment,
    ILogger<Stage08NotificationsDemoDataHostedService> logger)
    : BackgroundService
{
    private const string SeedBatch = "Stage08";
    private const int MaxRecordsPerCollection = 5_000;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!configuration.GetValue("Stage08:SeedData:Enabled", environment.IsDevelopment()))
        {
            return;
        }

        var profile = Stage08SeedProfile.From(configuration.GetValue("Stage08:SeedData:Profile", "Medium"));
        using var scope = serviceProvider.CreateScope();
        var createHandler = scope.ServiceProvider.GetRequiredService<CreateInAppNotificationHandler>();
        var markReadHandler = scope.ServiceProvider.GetRequiredService<MarkNotificationReadHandler>();

        var ensured = 0;
        var markedRead = 0;
        foreach (var seed in BuildNotifications(profile))
        {
            var result = await createHandler.HandleAsync(new CreateInAppNotificationCommand(seed.Request), stoppingToken);
            if (result.IsFailure)
            {
                logger.LogWarning("Stage 08 notification seed skipped {SeedKey}: {Code} {Message}", seed.Request.IdempotencyKey, result.Error.Code, result.Error.Message);
                continue;
            }

            ensured++;
            if (seed.MarkRead)
            {
                var markReadResult = await markReadHandler.HandleAsync(new MarkNotificationReadCommand(seed.Request.RecipientUserId, result.Value!.Id), stoppingToken);
                if (markReadResult.IsSuccess)
                {
                    markedRead++;
                }
            }
        }

        logger.LogInformation("Stage 08 notification seed profile {Profile} ensured {Notifications} notifications and marked {Read} read.", profile.Name, ensured, markedRead);
    }

    private static IReadOnlyList<NotificationSeed> BuildNotifications(Stage08SeedProfile profile)
    {
        var recipients = new[]
        {
            new RecipientSeed("customer.demo@servicemarketplace.local", "Customer"),
            new RecipientSeed("professional.demo@servicemarketplace.local", "Professional"),
            new RecipientSeed("admin.demo@servicemarketplace.local", "PlatformAdmin"),
            new RecipientSeed("root@servicemarketplace.local", "PlatformAdmin")
        };

        var templates = new[]
        {
            new NotificationTemplate("MessageReceived", "New message about {0}", "A new reply is waiting in the conversation for {0}.", "High", "ConversationId"),
            new NotificationTemplate("QuoteReceived", "New quote request for {0}", "A customer asked for details before accepting the quote for {0}.", "Normal", "QuoteRequestId"),
            new NotificationTemplate("QuoteUpdated", "Quote updated for {0}", "The quote for {0} now includes updated materials and timing notes.", "Normal", "QuoteId"),
            new NotificationTemplate("BookingConfirmed", "Booking confirmed for {0}", "The booking for {0} is confirmed with the selected arrival window.", "Normal", "BookingId"),
            new NotificationTemplate("BookingReminder", "Upcoming booking reminder for {0}", "A booking for {0} is coming up soon. Review access notes before arrival.", "Normal", "BookingId"),
            new NotificationTemplate("ProfessionalOnTheWay", "Professional is on the way for {0}", "The provider is on the way and will arrive inside the confirmed window.", "High", "BookingId"),
            new NotificationTemplate("RescheduleRequested", "New arrival window requested for {0}", "A provider requested a revised arrival window for {0}.", "High", "BookingId"),
            new NotificationTemplate("RescheduleAccepted", "Reschedule accepted for {0}", "The revised arrival window for {0} was accepted.", "Normal", "BookingId"),
            new NotificationTemplate("ServiceCompleted", "Service completed for {0}", "The provider marked {0} complete. Review the completion notes.", "Normal", "BookingId"),
            new NotificationTemplate("ReviewEligible", "Review ready for {0}", "You can now review the completed {0} service.", "Low", "BookingId"),
            new NotificationTemplate("ProviderApproved", "Provider profile approved", "Your provider profile is approved and visible for customer discovery.", "Normal", "ProviderId"),
            new NotificationTemplate("SupportUpdate", "Support update for {0}", "Support added an update to the case connected to {0}.", "High", "SupportCaseId"),
            new NotificationTemplate("SystemNotice", "Communication monitor update", "The communication monitor found conversations needing follow-up.", "Low", null),
            new NotificationTemplate("PaymentStatusChanged", "Future payment notification placeholder", "Payment status notifications are represented only as future-safe Stage 08 placeholders.", "Low", "PaymentTransactionId"),
            new NotificationTemplate("PayoutStatusChanged", "Future payout notification placeholder", "Payout status notifications are represented only as future-safe Stage 08 placeholders.", "Low", "PayoutId"),
            new NotificationTemplate("SubscriptionRenewalReminder", "Future subscription renewal placeholder", "Subscription renewal notifications are represented only as future-safe Stage 08 placeholders.", "Low", "SubscriptionId"),
            new NotificationTemplate("DisputeUpdate", "Future dispute update placeholder", "Dispute notifications are represented only as future-safe Stage 08 placeholders.", "Low", "DisputeId")
        };

        var services = new[]
        {
            "deep home cleaning",
            "AC repair",
            "kitchen plumbing",
            "electrical troubleshooting",
            "lawn maintenance",
            "appliance repair",
            "move-out cleaning",
            "water heater inspection",
            "garage door service",
            "seasonal HVAC maintenance",
            "interior painting",
            "smart lock installation"
        };

        var total = Math.Clamp(profile.Notifications, 1, MaxRecordsPerCollection);
        var seeds = new List<NotificationSeed>(total);
        for (var index = 0; index < total; index++)
        {
            var recipient = recipients[index % recipients.Length];
            var template = templates[(index * 7) % templates.Length];
            var service = services[index % services.Length];
            var ordinal = index + 1;
            var contextType = template.ContextType;
            var contextId = contextType is null ? null : $"stage08-{contextType.ToLowerInvariant()}-{ordinal:D4}-{Slug(service)}";
            var priority = index % 19 == 0 ? "High" : template.Priority;
            var subject = string.Format(template.SubjectTemplate, service);
            var body = BuildBody(template, recipient, service, index);

            // Keep root as an all-read validation perspective while distributing unread
            // notifications across customer, professional, and admin inboxes.
            var markRead = recipient.UserId.StartsWith("root@", StringComparison.OrdinalIgnoreCase)
                || index % 2 == 0
                || (recipient.Role == "PlatformAdmin" && index % 5 == 0);

            seeds.Add(New(
                recipient.UserId,
                template.Type,
                subject,
                body,
                priority,
                contextType,
                contextId,
                markRead,
                ordinal));
        }

        return seeds;
    }

    private static string BuildBody(NotificationTemplate template, RecipientSeed recipient, string service, int index)
    {
        var baseBody = string.Format(template.BodyTemplate, service);
        var timeframe = (index % 5) switch
        {
            0 => "Updated in the last 24 hours.",
            1 => "Part of this week's operational inbox.",
            2 => "Created for 30-day history validation.",
            3 => "Older than 60 days for archive-style filtering.",
            _ => "Included for mobile and web counter validation."
        };

        return $"{baseBody} {timeframe} Recipient perspective: {recipient.Role}.";
    }

    private static NotificationSeed New(
        string recipientUserId,
        string type,
        string subject,
        string body,
        string priority,
        string? contextType,
        string? contextId,
        bool markRead,
        int ordinal)
        => new(new CreateInAppNotificationRequest(
            recipientUserId,
            type,
            subject,
            body,
            priority,
            contextType,
            contextId,
            $"{SeedBatch}:notification:{ordinal:D4}"), markRead);

    private static string Slug(string value)
        => value.Replace(" ", "-", StringComparison.OrdinalIgnoreCase).Replace("/", "-", StringComparison.OrdinalIgnoreCase).ToLowerInvariant();

    private sealed record Stage08SeedProfile(string Name, int Notifications)
    {
        public static Stage08SeedProfile From(string? configured)
            => (configured ?? "Medium").Trim().ToLowerInvariant() switch
            {
                "small" => new("Small", 125),
                "large" => new("Large", MaxRecordsPerCollection),
                _ => new("Medium", 750)
            };
    }

    private sealed record RecipientSeed(string UserId, string Role);

    private sealed record NotificationTemplate(string Type, string SubjectTemplate, string BodyTemplate, string Priority, string? ContextType);

    private sealed record NotificationSeed(CreateInAppNotificationRequest Request, bool MarkRead);
}
