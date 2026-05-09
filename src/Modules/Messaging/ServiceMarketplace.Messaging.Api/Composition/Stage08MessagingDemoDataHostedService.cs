using ServiceMarketplace.Contracts.Messaging;
using ServiceMarketplace.Messaging.Application.UseCases;

namespace ServiceMarketplace.Messaging.Api.Composition;

public sealed class Stage08MessagingDemoDataHostedService(
    IServiceProvider serviceProvider,
    IConfiguration configuration,
    IHostEnvironment environment,
    ILogger<Stage08MessagingDemoDataHostedService> logger)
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
        var ensureHandler = scope.ServiceProvider.GetRequiredService<EnsureConversationThreadHandler>();
        var sendHandler = scope.ServiceProvider.GetRequiredService<SendConversationMessageHandler>();
        var systemHandler = scope.ServiceProvider.GetRequiredService<AddSystemConversationMessageHandler>();
        var markReadHandler = scope.ServiceProvider.GetRequiredService<MarkConversationReadHandler>();
        var closeHandler = scope.ServiceProvider.GetRequiredService<CloseConversationHandler>();
        var archiveHandler = scope.ServiceProvider.GetRequiredService<ArchiveConversationHandler>();

        var seededConversations = 0;
        var seededMessages = 0;
        foreach (var scenario in BuildScenarios(profile))
        {
            var threadResult = await ensureHandler.HandleAsync(
                new EnsureConversationThreadCommand(scenario.ActorUserId, scenario.EnsureRequest),
                stoppingToken);

            if (threadResult.IsFailure)
            {
                logger.LogWarning("Stage 08 messaging seed skipped {SeedKey}: {Code} {Message}", scenario.SeedKey, threadResult.Error.Code, threadResult.Error.Message);
                continue;
            }

            seededConversations++;
            var thread = threadResult.Value!;
            var threadId = thread.ThreadId;

            // Closed and archived conversations reject new user messages. On repeat runs the
            // deterministic message keys are already present, so skip replay instead of logging
            // noisy failures against finalized seed threads.
            if (string.Equals(thread.Status, "Active", StringComparison.OrdinalIgnoreCase))
            {
                foreach (var message in scenario.Messages)
                {
                    var messageResult = message.IsSystem
                        ? await systemHandler.HandleAsync(new AddSystemConversationMessageCommand(
                            scenario.ActorUserId,
                            threadId,
                            new AddSystemMessageRequest(message.Body, message.SystemCode ?? "stage08-system-event", $"{SeedBatch}:{scenario.SeedKey}:{message.Ordinal:D4}")),
                            stoppingToken)
                        : await sendHandler.HandleAsync(new SendConversationMessageCommand(
                            message.SenderUserId,
                            threadId,
                            new SendConversationMessageRequest(message.Body, $"{SeedBatch}:{scenario.SeedKey}:{message.Ordinal:D4}")),
                            stoppingToken);

                    if (messageResult.IsSuccess)
                    {
                        seededMessages++;
                    }
                    else
                    {
                        logger.LogWarning("Stage 08 message seed skipped {SeedKey}/{Ordinal}: {Code} {Message}", scenario.SeedKey, message.Ordinal, messageResult.Error.Code, messageResult.Error.Message);
                    }
                }

                foreach (var participantId in scenario.MarkReadFor)
                {
                    await markReadHandler.HandleAsync(new MarkConversationReadCommand(participantId, threadId), stoppingToken);
                }

                if (scenario.FinalStatus == Stage08ConversationFinalStatus.Closed)
                {
                    await closeHandler.HandleAsync(new CloseConversationCommand(scenario.ActorUserId, threadId), stoppingToken);
                }
                else if (scenario.FinalStatus == Stage08ConversationFinalStatus.Archived)
                {
                    await archiveHandler.HandleAsync(new ArchiveConversationCommand(scenario.ActorUserId, threadId), stoppingToken);
                }
            }
        }

        logger.LogInformation("Stage 08 messaging seed profile {Profile} ensured {Conversations} conversations and {Messages} message operations.", profile.Name, seededConversations, seededMessages);
    }

    private static IReadOnlyList<Stage08ConversationScenario> BuildScenarios(Stage08SeedProfile profile)
    {
        var customer = new ConversationParticipantRequest("customer.demo@servicemarketplace.local", "Demo Customer", "Customer");
        var professional = new ConversationParticipantRequest("professional.demo@servicemarketplace.local", "Demo Professional Services", "Professional");
        var admin = new ConversationParticipantRequest("admin.demo@servicemarketplace.local", "Demo Admin", "PlatformAdmin");
        var root = new ConversationParticipantRequest("root@servicemarketplace.local", "System Root", "PlatformAdmin");

        var scenarioTypes = new[]
        {
            new ScenarioTemplate("quote-inquiry", "QuoteRequestId", "Quote inquiry for {0}", "Customer is comparing scope and availability before accepting a quote.", Stage08ConversationFinalStatus.Active),
            new ScenarioTemplate("quote-clarification", "QuoteId", "Quote clarification for {0}", "Professional is clarifying included materials and timing.", Stage08ConversationFinalStatus.Active),
            new ScenarioTemplate("booking-coordination", "BookingId", "Booking coordination for {0}", "Customer and professional are confirming arrival and access details.", Stage08ConversationFinalStatus.Active),
            new ScenarioTemplate("arrival-window", "BookingId", "Arrival window for {0}", "Provider is confirming a practical arrival window.", Stage08ConversationFinalStatus.Active),
            new ScenarioTemplate("reschedule-request", "BookingId", "Reschedule request for {0}", "A new arrival window is being discussed.", Stage08ConversationFinalStatus.Active),
            new ScenarioTemplate("service-preparation", "BookingId", "Service preparation for {0}", "Customer is confirming materials, photos, and access instructions.", Stage08ConversationFinalStatus.Active),
            new ScenarioTemplate("completion-follow-up", "BookingId", "Completion follow-up for {0}", "Customer and professional are confirming service completion details.", Stage08ConversationFinalStatus.Closed),
            new ScenarioTemplate("satisfaction-follow-up", "BookingId", "Satisfaction follow-up for {0}", "Post-service follow-up is ready for review.", Stage08ConversationFinalStatus.Closed),
            new ScenarioTemplate("access-instructions", "BookingId", "Access instructions for {0}", "Professional needs parking, entry, or building instructions.", Stage08ConversationFinalStatus.Active),
            new ScenarioTemplate("support-review", "SupportCaseId", "Support review for {0}", "Support is monitoring a customer/provider coordination issue.", Stage08ConversationFinalStatus.Active),
            new ScenarioTemplate("closed-history", "BookingId", "Closed history for {0}", "Historical completed conversation used for closed-state validation.", Stage08ConversationFinalStatus.Closed),
            new ScenarioTemplate("archived-history", "BookingId", "Archived history for {0}", "Older archived conversation used for archive-state validation.", Stage08ConversationFinalStatus.Archived),
            new ScenarioTemplate("customer-unread", "ConversationId", "Unread customer follow-up for {0}", "Professional sent the latest reply, creating customer unread count.", Stage08ConversationFinalStatus.Active),
            new ScenarioTemplate("professional-unread", "ConversationId", "Unread professional follow-up for {0}", "Customer sent the latest reply, creating professional unread count.", Stage08ConversationFinalStatus.Active),
            new ScenarioTemplate("system-plus-reply", "SupportCaseId", "System update and reply for {0}", "System event plus one human reply for timeline rendering.", Stage08ConversationFinalStatus.Active),
            new ScenarioTemplate("long-thread", "BookingId", "Long coordination thread for {0}", "Extended conversation for scroll and pagination validation.", Stage08ConversationFinalStatus.Active)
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

        var messageTargets = AllocateMessageCounts(profile.Conversations, profile.Messages);
        var scenarios = new List<Stage08ConversationScenario>(profile.Conversations);
        for (var index = 0; index < profile.Conversations; index++)
        {
            var template = scenarioTypes[index % scenarioTypes.Length];
            var service = services[index % services.Length];
            var seedKey = $"stage08-conversation-{index + 1:D4}-{template.Key}";
            var includeSupport = template.Key.Contains("support", StringComparison.OrdinalIgnoreCase) || index % 11 == 0;
            var includeRoot = index % 23 == 0;
            ConversationParticipantRequest[] participants = includeSupport
                ? includeRoot
                    ? new[] { customer, professional, admin, root }
                    : new[] { customer, professional, admin }
                : new[] { customer, professional };

            var actor = includeSupport ? admin.UserId : index % 2 == 0 ? customer.UserId : professional.UserId;
            var relatedEntityId = $"{seedKey}-{Slug(service)}";
            var markReadFor = DetermineReadMarkers(index, template, customer.UserId, professional.UserId, includeSupport ? admin.UserId : null, includeRoot ? root.UserId : null);
            var messages = BuildMessages(index, messageTargets[index], customer.UserId, professional.UserId, includeSupport ? admin.UserId : null, service, template.Key);

            scenarios.Add(new Stage08ConversationScenario(
                seedKey,
                actor,
                new EnsureConversationThreadRequest(
                    template.ContextType,
                    relatedEntityId,
                    participants.Select(participant => participant.UserId).ToArray(),
                    participants,
                    string.Format(template.SubjectTemplate, service),
                    $"{template.ContextSummary} Scenario {index + 1:D4}; seed profile {profile.Name}."),
                markReadFor,
                messages,
                template.FinalStatus));
        }

        return scenarios;
    }

    private static IReadOnlyList<int> AllocateMessageCounts(int conversationCount, int messageTarget)
    {
        var cappedConversationCount = Math.Clamp(conversationCount, 1, MaxRecordsPerCollection);
        var cappedMessageTarget = Math.Clamp(messageTarget, cappedConversationCount, MaxRecordsPerCollection);
        var counts = Enumerable.Repeat(0, cappedConversationCount).ToArray();
        var longThreadCount = Math.Min(cappedMessageTarget / 4, cappedMessageTarget >= 1_000 ? 120 : 60);
        counts[0] = Math.Max(12, longThreadCount);

        var remaining = cappedMessageTarget - counts[0];
        for (var index = 1; index < counts.Length; index++)
        {
            var slots = counts.Length - index;
            counts[index] = Math.Max(1, remaining / slots);
            remaining -= counts[index];
        }

        return counts;
    }

    private static IReadOnlyList<Stage08MessageSeed> BuildMessages(int scenarioIndex, int count, string customerId, string professionalId, string? adminId, string service, string scenarioKey)
    {
        var customerBodies = new[]
        {
            "Can you confirm whether the quote includes materials for the {0}?",
            "The building has visitor parking behind the main entrance. I can add your name at the desk.",
            "Would Tuesday afternoon or Wednesday morning work better for this service?",
            "I uploaded photos of the area so you can confirm the scope before arrival.",
            "Please let me know if cleanup after the work is included.",
            "The side gate code will be active from 8:00 AM to noon.",
            "Thanks, I reviewed the updated quote and the timing works for me.",
            "Can you bring the replacement part, or should I order it ahead of time?"
        };
        var professionalBodies = new[]
        {
            "I'm available Tuesday afternoon or Wednesday morning. Either window works on my side.",
            "The quote includes standard materials. Specialty parts would be confirmed before purchase.",
            "I'll arrive between 9:00 and 9:30 AM and message when I'm on the way.",
            "The photos help. I’ll bring the extra ladder and protective covers.",
            "Cleanup is included before I mark the job complete.",
            "A prior job is running long. Would 3:30 PM still work today?",
            "I can complete the first visit and schedule a follow-up only if the part needs ordering.",
            "Please keep the utility room accessible for about 45 minutes."
        };
        var systemBodies = new[]
        {
            "Quote details were updated with the included materials note.",
            "Your booking has been confirmed for the selected arrival window.",
            "The provider requested a new arrival window.",
            "Support has joined the conversation to help review this case.",
            "The service was marked complete and is ready for review."
        };

        var messages = new List<Stage08MessageSeed>(Math.Clamp(count, 1, MaxRecordsPerCollection));
        for (var ordinal = 1; ordinal <= count; ordinal++)
        {
            if (ordinal == 1 && scenarioKey == "system-plus-reply")
            {
                messages.Add(new(ordinal, "system", "A scheduling update was added to this conversation.", true, "schedule.updated"));
                continue;
            }

            if (ordinal % 9 == 0)
            {
                messages.Add(new(ordinal, "system", systemBodies[(scenarioIndex + ordinal) % systemBodies.Length], true, SystemCodeFor(scenarioKey)));
                continue;
            }

            if (adminId is not null && ordinal % 13 == 0)
            {
                messages.Add(new(ordinal, adminId, "Support is reviewing the timeline and will keep both sides updated if anything changes.", true, "support.reviewing"));
                continue;
            }

            var sender = (scenarioIndex + ordinal) % 2 == 0 ? customerId : professionalId;
            var template = sender == customerId
                ? customerBodies[(scenarioIndex + ordinal) % customerBodies.Length]
                : professionalBodies[(scenarioIndex + ordinal) % professionalBodies.Length];
            messages.Add(new(ordinal, sender, string.Format(template, service), false, null));
        }

        return messages;
    }

    private static IReadOnlyList<string> DetermineReadMarkers(int index, ScenarioTemplate template, string customerId, string professionalId, string? adminId, string? rootId)
    {
        if (template.Key == "customer-unread")
        {
            return new[] { professionalId };
        }

        if (template.Key == "professional-unread")
        {
            return new[] { customerId };
        }

        if (index % 6 == 0)
        {
            return new[] { customerId, professionalId, adminId, rootId }.OfType<string>().Where(id => !string.IsNullOrWhiteSpace(id)).ToArray();
        }

        if (index % 3 == 0)
        {
            return new[] { customerId };
        }

        return index % 3 == 1 ? new[] { professionalId } : Array.Empty<string>();
    }

    private static string SystemCodeFor(string scenarioKey)
        => scenarioKey switch
        {
            "quote-inquiry" or "quote-clarification" => "quote.updated",
            "reschedule-request" => "booking.reschedule_requested",
            "completion-follow-up" or "satisfaction-follow-up" => "booking.completed",
            "support-review" or "system-plus-reply" => "support.joined",
            _ => "stage08.system"
        };

    private static string Slug(string value)
        => value.Replace(" ", "-", StringComparison.OrdinalIgnoreCase).Replace("/", "-", StringComparison.OrdinalIgnoreCase).ToLowerInvariant();

    private sealed record Stage08SeedProfile(string Name, int Conversations, int Messages)
    {
        public static Stage08SeedProfile From(string? configured)
            => (configured ?? "Medium").Trim().ToLowerInvariant() switch
            {
                "small" => new("Small", 25, 250),
                "large" => new("Large", 1_000, MaxRecordsPerCollection),
                _ => new("Medium", 125, 1_250)
            };
    }

    private sealed record ScenarioTemplate(string Key, string ContextType, string SubjectTemplate, string ContextSummary, Stage08ConversationFinalStatus FinalStatus);

    private enum Stage08ConversationFinalStatus
    {
        Active,
        Closed,
        Archived
    }

    private sealed record Stage08ConversationScenario(
        string SeedKey,
        string ActorUserId,
        EnsureConversationThreadRequest EnsureRequest,
        IReadOnlyList<string> MarkReadFor,
        IReadOnlyList<Stage08MessageSeed> Messages,
        Stage08ConversationFinalStatus FinalStatus);

    private sealed record Stage08MessageSeed(int Ordinal, string SenderUserId, string Body, bool IsSystem, string? SystemCode);
}
