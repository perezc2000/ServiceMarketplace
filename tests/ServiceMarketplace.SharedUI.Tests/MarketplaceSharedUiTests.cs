using Microsoft.AspNetCore.Components;
using ServiceMarketplace.Contracts.Messaging;
using ServiceMarketplace.Contracts.Marketplace;
using ServiceMarketplace.Contracts.Parties;
using ServiceMarketplace.Contracts.Reputation;
using ServiceMarketplace.SharedUI.Components.Feature.Booking;
using ServiceMarketplace.SharedUI.Components.Feature.Marketplace;

namespace ServiceMarketplace.SharedUI.Tests;

[TestClass]
public sealed class MarketplaceSharedUiTests
{
    [TestMethod]
    public async Task ServiceDiscoveryWorkspace_RendersFilters_AndResults()
    {
        var html = await SharedUiRenderer.RenderAsync<ServiceDiscoveryWorkspace>(new Dictionary<string, object?>
        {
            [nameof(ServiceDiscoveryWorkspace.IsLoaded)] = true,
            [nameof(ServiceDiscoveryWorkspace.Filter)] = new ServiceDiscoveryFilterModel
            {
                Query = "cleaning",
                CategorySlug = "cleaning",
                CoverageZoneCode = "CCS-WEST",
                SortBy = "price_desc",
                VerifiedOnly = true
            },
            [nameof(ServiceDiscoveryWorkspace.Categories)] =
                new[]
                {
                    new ServiceCategoryResponse("category-1", "Residential Cleaning", "cleaning", null, true, "Home", ["cleaning"], 0, DateTime.UtcNow, DateTime.UtcNow)
                },
            [nameof(ServiceDiscoveryWorkspace.Results)] =
                new[]
                {
                    new ServiceOfferingSearchItemResponse(
                        "offering-1",
                        "provider-1",
                        "provider-clean",
                        "Provider Clean",
                        "Provider Clean LLC",
                        "category-1",
                        "cleaning",
                        "Residential Cleaning",
                        "Recurring home cleaning",
                        "Weekly recurring residential cleaning with kitchen, bathroom, and floor care included.",
                        "Fixed",
                        80m,
                        null,
                        null,
                        "USD",
                        120,
                        ["CCS-WEST"],
                        ["Caracas West"],
                        ["Verified provider"],
                        true,
                        false,
                        false,
                        4.8m,
                        12,
                        30,
                        95)
                },
            [nameof(ServiceDiscoveryWorkspace.TotalCount)] = 1
        });

        StringAssert.Contains(html, "Discover services");
        StringAssert.Contains(html, "Recurring home cleaning");
        StringAssert.Contains(html, "View provider profile");
        StringAssert.Contains(html, "Verified provider");
    }

    [TestMethod]
    public async Task ProviderPublicProfileWorkspace_RendersTrustCoverage_AndOfferings()
    {
        var html = await SharedUiRenderer.RenderAsync<ProviderPublicProfileWorkspace>(new Dictionary<string, object?>
        {
            [nameof(ProviderPublicProfileWorkspace.IsLoaded)] = true,
            [nameof(ProviderPublicProfileWorkspace.Profile)] =
                new MarketplaceProviderPublicProfileResponse(
                    "provider-1",
                    "provider-clean",
                    "Provider Clean",
                    "Provider Clean LLC",
                    "Verified provider with visible onboarding signals.",
                    ["Verified provider"],
                    true,
                    ["CCS-WEST"],
                    ["Caracas West"],
                    [
                        new ProviderOfferingSummaryResponse(
                            "offering-1",
                            "provider-1",
                            "category-1",
                            "Residential Cleaning",
                            "cleaning",
                            "Recurring home cleaning",
                            "Weekly recurring residential cleaning with kitchen, bathroom, and floor care included.",
                            "Fixed",
                            80m,
                            null,
                            null,
                            "USD",
                            120,
                            "ProviderCoverage",
                            "ProviderAvailability",
                            false,
                            false,
                            "Active",
                            ["recurring", "cleaning"],
                            DateTime.UtcNow,
                            DateTime.UtcNow,
                            DateTime.UtcNow)
                    ],
                    4.8m,
                    12,
                    30,
                    95,
                    ["Customers mention punctual arrivals and detailed kitchen work."])
        });

        StringAssert.Contains(html, "Provider trust");
        StringAssert.Contains(html, "Caracas West");
        StringAssert.Contains(html, "Recurring home cleaning");
        StringAssert.Contains(html, "Customers mention punctual arrivals");
    }

    [TestMethod]
    public async Task TaxonomyManagementWorkspace_RendersCatalog_AndEditor()
    {
        var html = await SharedUiRenderer.RenderAsync<TaxonomyManagementWorkspace>(new Dictionary<string, object?>
        {
            [nameof(TaxonomyManagementWorkspace.IsLoaded)] = true,
            [nameof(TaxonomyManagementWorkspace.Editor)] = new TaxonomyEditorModel
            {
                Id = "category-1",
                Name = "Residential Cleaning",
                Slug = "cleaning",
                Vertical = "Home",
                TagsCsv = "deep-clean, recurring",
                SortOrderText = "1"
            },
            [nameof(TaxonomyManagementWorkspace.Categories)] =
                new[]
                {
                    new ServiceCategoryResponse("category-1", "Residential Cleaning", "cleaning", null, true, "Home", ["cleaning"], 1, DateTime.UtcNow, DateTime.UtcNow)
                }
        });

        StringAssert.Contains(html, "Taxonomy catalog");
        StringAssert.Contains(html, "Residential Cleaning");
        StringAssert.Contains(html, "Save category");
        StringAssert.Contains(html, "Deactivate");
    }

    [TestMethod]
    public async Task ProviderOfferingsWorkspace_RendersOfferingList_AndEditor()
    {
        var html = await SharedUiRenderer.RenderAsync<ProviderOfferingsWorkspace>(new Dictionary<string, object?>
        {
            [nameof(ProviderOfferingsWorkspace.IsLoaded)] = true,
            [nameof(ProviderOfferingsWorkspace.Editor)] = new ProviderOfferingEditorModel
            {
                Id = "offering-1",
                CategoryId = "category-1",
                Title = "Recurring home cleaning",
                Description = "Weekly recurring residential cleaning with kitchen, bathroom, and floor care included.",
                PricingModel = "Fixed",
                BasePriceText = "80",
                Currency = "USD",
                EstimatedDurationMinutesText = "120"
            },
            [nameof(ProviderOfferingsWorkspace.Categories)] =
                new[]
                {
                    new ServiceCategoryResponse("category-1", "Residential Cleaning", "cleaning", null, true, "Home", ["cleaning"], 0, DateTime.UtcNow, DateTime.UtcNow)
                },
            [nameof(ProviderOfferingsWorkspace.Offerings)] =
                new[]
                {
                    new ProviderOfferingSummaryResponse(
                        "offering-1",
                        "provider-1",
                        "category-1",
                        "Residential Cleaning",
                        "cleaning",
                        "Recurring home cleaning",
                        "Weekly recurring residential cleaning with kitchen, bathroom, and floor care included.",
                        "Fixed",
                        80m,
                        null,
                        null,
                        "USD",
                        120,
                        "ProviderCoverage",
                        "ProviderAvailability",
                        false,
                        false,
                        "Draft",
                        ["recurring", "cleaning"],
                        DateTime.UtcNow,
                        DateTime.UtcNow,
                        null)
                }
        });

        StringAssert.Contains(html, "Current offerings");
        StringAssert.Contains(html, "Recurring home cleaning");
        StringAssert.Contains(html, "Save offering");
        StringAssert.Contains(html, "Activate");
    }

    [TestMethod]
    public async Task MarketplaceWorkspaces_TriggerExpectedCallbacks()
    {
        var searchCount = 0;
        var resetCount = 0;
        var selectedCategoryId = string.Empty;
        var selectedOfferingId = string.Empty;
        var activationRequest = new CategoryActivationRequest(string.Empty, false);
        var statusRequest = new OfferingStatusActionRequest(string.Empty, string.Empty);

        var discovery = new ServiceDiscoveryWorkspace
        {
            Filter = new ServiceDiscoveryFilterModel(),
            OnSearch = EventCallback.Factory.Create(this, () => searchCount++),
            OnReset = EventCallback.Factory.Create(this, () => resetCount++)
        };
        var taxonomy = new TaxonomyManagementWorkspace
        {
            Editor = new TaxonomyEditorModel(),
            OnSelectCategory = EventCallback.Factory.Create<string>(this, value => selectedCategoryId = value),
            OnActivationChange = EventCallback.Factory.Create<CategoryActivationRequest>(this, value => activationRequest = value)
        };
        var offerings = new ProviderOfferingsWorkspace
        {
            Editor = new ProviderOfferingEditorModel(),
            OnSelectOffering = EventCallback.Factory.Create<string>(this, value => selectedOfferingId = value),
            OnStatusChange = EventCallback.Factory.Create<OfferingStatusActionRequest>(this, value => statusRequest = value)
        };

        await discovery.TriggerSearchAsync();
        await discovery.TriggerResetAsync();
        await taxonomy.TriggerSelectCategoryAsync("category-1");
        await taxonomy.TriggerActivationChangeAsync("category-1", true);
        await offerings.TriggerSelectOfferingAsync("offering-1");
        await offerings.TriggerStatusChangeAsync("offering-1", "Active");

        Assert.AreEqual(1, searchCount);
        Assert.AreEqual(1, resetCount);
        Assert.AreEqual("category-1", selectedCategoryId);
        Assert.AreEqual("category-1", activationRequest.CategoryId);
        Assert.IsTrue(activationRequest.IsActive);
        Assert.AreEqual("offering-1", selectedOfferingId);
        Assert.AreEqual("offering-1", statusRequest.OfferingId);
        Assert.AreEqual("Active", statusRequest.Status);
    }

    [TestMethod]
    public async Task QuoteWorkspaces_RenderQuoteRequestInboxAndComparison()
    {
        var utcNow = DateTime.SpecifyKind(new DateTime(2026, 4, 11, 10, 0, 0), DateTimeKind.Utc);
        var requestHtml = await SharedUiRenderer.RenderAsync<CustomerQuoteRequestWorkspace>(new Dictionary<string, object?>
        {
            [nameof(CustomerQuoteRequestWorkspace.IsLoaded)] = true,
            [nameof(CustomerQuoteRequestWorkspace.Editor)] = new CustomerQuoteRequestEditorModel
            {
                CategoryId = "category-1",
                CoverageZoneCode = "CCS-WEST",
                PreferredStartsAtUtcText = utcNow.AddDays(1).ToString("u"),
                PreferredEndsAtUtcText = utcNow.AddDays(1).AddHours(2).ToString("u"),
                Description = "Need a recurring residential cleaning visit for a two-bedroom apartment next week.",
                Urgency = "Standard",
                BudgetMinText = "50",
                BudgetMaxText = "120",
                Currency = "USD"
            },
            [nameof(CustomerQuoteRequestWorkspace.Categories)] =
                new[]
                {
                    new ServiceCategoryResponse("category-1", "Residential Cleaning", "cleaning", null, true, "Home", ["cleaning"], 0, utcNow, utcNow)
                },
            [nameof(CustomerQuoteRequestWorkspace.QuoteRequests)] =
                new[]
                {
                    new QuoteRequestSummaryResponse("request-1", "customer-1", "category-1", "Residential Cleaning", null, "CCS-WEST", utcNow.AddDays(1), utcNow.AddDays(1).AddHours(2), "Need a recurring residential cleaning visit for a two-bedroom apartment next week.", "Standard", 50m, 120m, "USD", "ProviderResponded", ["provider-1"], [], 1, utcNow, utcNow, utcNow.AddDays(7), null, null, null)
                }
        });

        var comparisonHtml = await SharedUiRenderer.RenderAsync<QuoteComparisonWorkspace>(new Dictionary<string, object?>
        {
            [nameof(QuoteComparisonWorkspace.IsLoaded)] = true,
            [nameof(QuoteComparisonWorkspace.Conversation)] = new ConversationComposerModel { Body = "Does your quote include supplies?" },
            [nameof(QuoteComparisonWorkspace.Messages)] =
                new[]
                {
                    new ConversationMessageResponse("message-1", "thread-1", "user-provider-1", "Yes, cleaning supplies are included.", "Sent", utcNow, utcNow)
                },
            [nameof(QuoteComparisonWorkspace.SelectedConversationQuoteId)] = "quote-1",
            [nameof(QuoteComparisonWorkspace.Comparison)] =
                new QuoteComparisonResponse(
                    new QuoteRequestSummaryResponse("request-1", "customer-1", "category-1", "Residential Cleaning", null, "CCS-WEST", utcNow.AddDays(1), utcNow.AddDays(1).AddHours(2), "Need a recurring residential cleaning visit for a two-bedroom apartment next week.", "Standard", 50m, 120m, "USD", "ProviderResponded", ["provider-1"], [], 1, utcNow, utcNow, utcNow.AddDays(7), null, null, null),
                    [
                        new QuoteComparisonItemResponse("quote-1", "request-1", "provider-1", "user-provider-1", "provider-clean", "Provider Clean", "Provider Clean LLC", "Verified provider", ["Verified provider"], true, 95m, "USD", utcNow.AddDays(2), utcNow.AddDays(2).AddHours(2), "We can complete this in one visit.", false, "Submitted", utcNow, utcNow, "quote-request-provider", "request-1:provider-1")
                    ],
                    null)
        });

        var inboxHtml = await SharedUiRenderer.RenderAsync<ProviderQuoteInboxWorkspace>(new Dictionary<string, object?>
        {
            [nameof(ProviderQuoteInboxWorkspace.IsLoaded)] = true,
            [nameof(ProviderQuoteInboxWorkspace.SelectedQuoteRequestId)] = "request-1",
            [nameof(ProviderQuoteInboxWorkspace.Editor)] = new ProviderQuoteResponseEditorModel
            {
                PriceEstimateText = "95",
                Currency = "USD",
                TimelineStartsAtUtcText = utcNow.AddDays(2).ToString("u"),
                TimelineEndsAtUtcText = utcNow.AddDays(2).AddHours(2).ToString("u"),
                Notes = "We can complete this in one visit."
            },
            [nameof(ProviderQuoteInboxWorkspace.Conversation)] = new ConversationComposerModel { Body = "Can you confirm whether parking is available?" },
            [nameof(ProviderQuoteInboxWorkspace.Requests)] =
                new[]
                {
                    new ProviderQuoteInboxItemResponse("request-1", "user-customer-1", "category-1", "Residential Cleaning", null, "CCS-WEST", utcNow.AddDays(1), utcNow.AddDays(1).AddHours(2), "Need a recurring residential cleaning visit for a two-bedroom apartment next week.", "Standard", 50m, 120m, "USD", "Submitted", false, 0, utcNow, utcNow.AddDays(7))
                }
        });

        StringAssert.Contains(requestHtml, "New quote request");
        StringAssert.Contains(requestHtml, "Compare quotes");
        StringAssert.Contains(comparisonHtml, "Quotes received");
        StringAssert.Contains(comparisonHtml, "Open conversation");
        StringAssert.Contains(inboxHtml, "Quote inbox");
        StringAssert.Contains(inboxHtml, "Submit provider quote");
    }

    [TestMethod]
    public async Task QuoteWorkspaces_TriggerExpectedCallbacks()
    {
        var submitted = 0;
        var openedComparison = string.Empty;
        var cancelledRequestId = string.Empty;
        QuoteAcceptanceActionRequest? acceptance = null;
        QuoteConversationRequest? conversationRequest = null;
        var inboxSelection = string.Empty;
        ProviderQuoteSubmissionActionRequest? providerSubmission = null;
        ProviderQuoteInboxItemResponse? inboxConversation = null;
        var sentMessages = 0;

        var requestWorkspace = new CustomerQuoteRequestWorkspace
        {
            Editor = new CustomerQuoteRequestEditorModel(),
            OnSubmit = EventCallback.Factory.Create(this, () => submitted++),
            OnOpenComparison = EventCallback.Factory.Create<string>(this, value => openedComparison = value),
            OnCancelRequest = EventCallback.Factory.Create<string>(this, value => cancelledRequestId = value)
        };

        var comparisonWorkspace = new QuoteComparisonWorkspace
        {
            Conversation = new ConversationComposerModel(),
            OnAcceptQuote = EventCallback.Factory.Create<QuoteAcceptanceActionRequest>(this, value => acceptance = value),
            OnOpenConversation = EventCallback.Factory.Create<QuoteConversationRequest>(this, value => conversationRequest = value),
            OnSendMessage = EventCallback.Factory.Create(this, () => sentMessages++)
        };

        var inboxWorkspace = new ProviderQuoteInboxWorkspace
        {
            Editor = new ProviderQuoteResponseEditorModel(),
            Conversation = new ConversationComposerModel(),
            OnSelectRequest = EventCallback.Factory.Create<string>(this, value => inboxSelection = value),
            OnSubmitQuote = EventCallback.Factory.Create<ProviderQuoteSubmissionActionRequest>(this, value => providerSubmission = value),
            OnOpenConversation = EventCallback.Factory.Create<ProviderQuoteInboxItemResponse>(this, value => inboxConversation = value),
            OnSendMessage = EventCallback.Factory.Create(this, () => sentMessages++)
        };

        var quote = new QuoteComparisonItemResponse("quote-1", "request-1", "provider-1", "user-provider-1", "provider-clean", "Provider Clean", "Provider Clean LLC", "Verified provider", ["Verified provider"], true, 95m, "USD", DateTime.UtcNow, DateTime.UtcNow.AddHours(2), "We can complete this in one visit.", false, "Submitted", DateTime.UtcNow, DateTime.UtcNow, "quote-request-provider", "request-1:provider-1");
        var inboxItem = new ProviderQuoteInboxItemResponse("request-1", "user-customer-1", "category-1", "Residential Cleaning", null, "CCS-WEST", DateTime.UtcNow, DateTime.UtcNow.AddHours(2), "Need a recurring residential cleaning visit for a two-bedroom apartment next week.", "Standard", 50m, 120m, "USD", "Submitted", false, 0, DateTime.UtcNow, DateTime.UtcNow.AddDays(7));

        await requestWorkspace.TriggerSubmitAsync();
        await requestWorkspace.TriggerOpenComparisonAsync("request-1");
        await requestWorkspace.TriggerCancelRequestAsync("request-1");
        await comparisonWorkspace.TriggerAcceptQuoteAsync("request-1", "quote-1");
        await comparisonWorkspace.TriggerOpenConversationAsync(quote);
        await comparisonWorkspace.TriggerSendMessageAsync();
        await inboxWorkspace.TriggerSelectRequestAsync("request-1");
        await inboxWorkspace.TriggerSubmitQuoteAsync("request-1");
        await inboxWorkspace.TriggerOpenConversationAsync(inboxItem);
        await inboxWorkspace.TriggerSendMessageAsync();

        Assert.AreEqual(1, submitted);
        Assert.AreEqual("request-1", openedComparison);
        Assert.AreEqual("request-1", cancelledRequestId);
        Assert.IsNotNull(acceptance);
        Assert.AreEqual("quote-1", acceptance!.QuoteId);
        Assert.IsNotNull(conversationRequest);
        Assert.AreEqual("quote-request-provider", conversationRequest!.RelatedEntityType);
        Assert.AreEqual("request-1", inboxSelection);
        Assert.IsNotNull(providerSubmission);
        Assert.AreEqual("request-1", providerSubmission!.QuoteRequestId);
        Assert.IsNotNull(inboxConversation);
        Assert.AreEqual("request-1", inboxConversation!.QuoteRequestId);
        Assert.AreEqual(2, sentMessages);
    }

    [TestMethod]
    public async Task BookingWorkspaces_RenderCustomerProviderAndAdminViews()
    {
        var utcNow = DateTime.SpecifyKind(new DateTime(2026, 4, 12, 9, 0, 0), DateTimeKind.Utc);
        var bookingSummary = new BookingSummaryResponse(
            "booking-1",
            "InstantBooking",
            null,
            null,
            "offering-1",
            "category-1",
            "Recurring home cleaning",
            "customer-1",
            "provider-1",
            "provider-clean",
            "Provider Clean",
            "CCS-WEST",
            "AwaitingProviderConfirmation",
            utcNow.AddDays(1),
            utcNow.AddDays(1).AddHours(2),
            80m,
            "USD",
            false,
            utcNow);
        var bookingDetail = new BookingDetailResponse(
            "booking-1",
            "InstantBooking",
            null,
            null,
            "offering-1",
            "category-1",
            "Recurring home cleaning",
            "customer-1",
            "provider-1",
            "provider-clean",
            "Provider Clean",
            "CCS-WEST",
            utcNow.AddDays(1),
            utcNow.AddDays(1).AddHours(2),
            new BookingAddressResponse("123 Main Street", null, "Caracas", "Distrito Capital", "1010", "VE", "Service"),
            80m,
            "USD",
            "Fixed",
            false,
            "Customer note",
            "",
            "PendingCustomerConfirmation",
            utcNow,
            utcNow,
            null,
            null,
            null,
            null,
            null,
            null,
            [],
            null,
            [new BookingStatusHistoryItemResponse("PendingCustomerConfirmation", "System", "Created", "Booking created from AcceptedQuote.", utcNow)],
            new BookingAvailableActionsResponse(
                true,
                true,
                true,
                false,
                false,
                true,
                true,
                true,
                true,
                false,
                false,
                true,
                true,
                true));

        var customerHtml = await SharedUiRenderer.RenderAsync<CustomerBookingsWorkspace>(new Dictionary<string, object?>
        {
            [nameof(CustomerBookingsWorkspace.IsLoaded)] = true,
            [nameof(CustomerBookingsWorkspace.InstantEditor)] = new InstantBookingEditorModel
            {
                OfferingId = "offering-1",
                CoverageZoneCode = "CCS-WEST",
                ScheduledStartsAtUtcText = utcNow.AddDays(1).ToString("u"),
                ScheduledEndsAtUtcText = utcNow.AddDays(1).AddHours(2).ToString("u"),
                Line1 = "123 Main Street",
                City = "Caracas",
                Region = "Distrito Capital",
                PostalCode = "1010",
                CountryCode = "VE"
            },
            [nameof(CustomerBookingsWorkspace.ConfirmationEditor)] = new BookingConfirmationEditorModel(),
            [nameof(CustomerBookingsWorkspace.RescheduleEditor)] = new BookingRescheduleEditorModel(),
            [nameof(CustomerBookingsWorkspace.ReviewEditor)] = new BookingReviewEditorModel(),
            [nameof(CustomerBookingsWorkspace.InstantBookOfferings)] = new[] { new ServiceOfferingSearchItemResponse("offering-1", "provider-1", "provider-clean", "Provider Clean", "Provider Clean LLC", "category-1", "cleaning", "Residential Cleaning", "Recurring home cleaning", "Weekly recurring residential cleaning with kitchen, bathroom, and floor care included.", "Fixed", 80m, null, null, "USD", 120, ["CCS-WEST"], ["Caracas West"], ["Verified provider"], true, true, false, 4.8m, 12, 30, 95) },
            [nameof(CustomerBookingsWorkspace.Bookings)] = new[] { bookingSummary },
            [nameof(CustomerBookingsWorkspace.SelectedBooking)] = bookingDetail,
            [nameof(CustomerBookingsWorkspace.ReviewContext)] = new CustomerBookingReviewContextResponse("booking-1", "provider-1", "customer-1", true, null)
        });

        var providerHtml = await SharedUiRenderer.RenderAsync<ProviderBookingsWorkspace>(new Dictionary<string, object?>
        {
            [nameof(ProviderBookingsWorkspace.IsLoaded)] = true,
            [nameof(ProviderBookingsWorkspace.Editor)] = new ProviderBookingExecutionEditorModel(),
            [nameof(ProviderBookingsWorkspace.RescheduleEditor)] = new BookingRescheduleEditorModel(),
            [nameof(ProviderBookingsWorkspace.Bookings)] = new[] { bookingSummary with { Status = "AwaitingProviderConfirmation" } },
            [nameof(ProviderBookingsWorkspace.SelectedBooking)] = bookingDetail with { Status = "AwaitingProviderConfirmation", ConfirmedUtc = null },
            [nameof(ProviderBookingsWorkspace.Schedule)] = new ProviderBookingScheduleResponse(
                [new AvailabilityWindowInput(DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(18, 0))],
                [new TimeRangeInput(utcNow.AddDays(3), utcNow.AddDays(3).AddHours(2))],
                [bookingSummary])
        });

        var adminHtml = await SharedUiRenderer.RenderAsync<AdminBookingsWorkspace>(new Dictionary<string, object?>
        {
            [nameof(AdminBookingsWorkspace.IsLoaded)] = true,
            [nameof(AdminBookingsWorkspace.Bookings)] = new[] { bookingSummary },
            [nameof(AdminBookingsWorkspace.SelectedBooking)] = bookingDetail
        });

        StringAssert.Contains(customerHtml, "Instant booking");
        StringAssert.Contains(customerHtml, "Create instant booking");
        StringAssert.Contains(providerHtml, "Schedule foundation");
        StringAssert.Contains(providerHtml, "Accept booking");
        StringAssert.Contains(adminHtml, "Marketplace bookings");
        StringAssert.Contains(adminHtml, "Inspect booking");
    }

    [TestMethod]
    public async Task BookingWorkspaces_TriggerExpectedCallbacks()
    {
        var createdInstant = 0;
        var selectedCustomerBooking = string.Empty;
        var confirmedCustomerBooking = string.Empty;
        var cancelledCustomerBooking = string.Empty;
        var requestedCustomerReschedule = string.Empty;
        var acceptedCustomerReschedule = string.Empty;
        var declinedCustomerReschedule = string.Empty;
        var reviewedBooking = string.Empty;
        var selectedProviderBooking = string.Empty;
        var acceptedProviderBooking = string.Empty;
        var rejectedProviderBooking = string.Empty;
        var requestedProviderReschedule = string.Empty;
        var acceptedProviderReschedule = string.Empty;
        var declinedProviderReschedule = string.Empty;
        var startedProviderBooking = string.Empty;
        var evidenceProviderBooking = string.Empty;
        var completedProviderBooking = string.Empty;
        var selectedAdminBooking = string.Empty;

        var customer = new CustomerBookingsWorkspace
        {
            InstantEditor = new InstantBookingEditorModel(),
            ConfirmationEditor = new BookingConfirmationEditorModel(),
            RescheduleEditor = new BookingRescheduleEditorModel(),
            ReviewEditor = new BookingReviewEditorModel(),
            ReviewContext = new CustomerBookingReviewContextResponse("booking-1", "provider-1", "customer-1", true, null),
            OnCreateInstantBooking = EventCallback.Factory.Create(this, () => createdInstant++),
            OnSelectBooking = EventCallback.Factory.Create<string>(this, value => selectedCustomerBooking = value),
            OnConfirmBooking = EventCallback.Factory.Create<string>(this, value => confirmedCustomerBooking = value),
            OnCancelBooking = EventCallback.Factory.Create<string>(this, value => cancelledCustomerBooking = value),
            OnRequestReschedule = EventCallback.Factory.Create<string>(this, value => requestedCustomerReschedule = value),
            OnAcceptReschedule = EventCallback.Factory.Create<string>(this, value => acceptedCustomerReschedule = value),
            OnDeclineReschedule = EventCallback.Factory.Create<string>(this, value => declinedCustomerReschedule = value),
            OnSubmitReview = EventCallback.Factory.Create<string>(this, value => reviewedBooking = value)
        };

        var provider = new ProviderBookingsWorkspace
        {
            Editor = new ProviderBookingExecutionEditorModel(),
            RescheduleEditor = new BookingRescheduleEditorModel(),
            OnSelectBooking = EventCallback.Factory.Create<string>(this, value => selectedProviderBooking = value),
            OnAcceptBooking = EventCallback.Factory.Create<string>(this, value => acceptedProviderBooking = value),
            OnRejectBooking = EventCallback.Factory.Create<string>(this, value => rejectedProviderBooking = value),
            OnRequestReschedule = EventCallback.Factory.Create<string>(this, value => requestedProviderReschedule = value),
            OnAcceptReschedule = EventCallback.Factory.Create<string>(this, value => acceptedProviderReschedule = value),
            OnDeclineReschedule = EventCallback.Factory.Create<string>(this, value => declinedProviderReschedule = value),
            OnStartWork = EventCallback.Factory.Create<string>(this, value => startedProviderBooking = value),
            OnUploadEvidence = EventCallback.Factory.Create<string>(this, value => evidenceProviderBooking = value),
            OnCompleteWork = EventCallback.Factory.Create<string>(this, value => completedProviderBooking = value)
        };

        var admin = new AdminBookingsWorkspace
        {
            OnSelectBooking = EventCallback.Factory.Create<string>(this, value => selectedAdminBooking = value)
        };

        await customer.TriggerCreateInstantBookingAsync();
        await customer.TriggerSelectBookingAsync("booking-1");
        await customer.TriggerConfirmBookingAsync("booking-1");
        await customer.TriggerCancelBookingAsync("booking-1");
        await customer.TriggerRequestRescheduleAsync("booking-1");
        await customer.TriggerAcceptRescheduleAsync("booking-1");
        await customer.TriggerDeclineRescheduleAsync("booking-1");
        await customer.TriggerSubmitReviewAsync("booking-1");

        await provider.TriggerSelectBookingAsync("booking-1");
        await provider.TriggerAcceptBookingAsync("booking-1");
        await provider.TriggerRejectBookingAsync("booking-1");
        await provider.TriggerRequestRescheduleAsync("booking-1");
        await provider.TriggerAcceptRescheduleAsync("booking-1");
        await provider.TriggerDeclineRescheduleAsync("booking-1");
        await provider.TriggerStartWorkAsync("booking-1");
        await provider.TriggerUploadEvidenceAsync("booking-1");
        await provider.TriggerCompleteWorkAsync("booking-1");

        await admin.TriggerSelectBookingAsync("booking-1");

        Assert.AreEqual(1, createdInstant);
        Assert.AreEqual("booking-1", selectedCustomerBooking);
        Assert.AreEqual("booking-1", confirmedCustomerBooking);
        Assert.AreEqual("booking-1", cancelledCustomerBooking);
        Assert.AreEqual("booking-1", requestedCustomerReschedule);
        Assert.AreEqual("booking-1", acceptedCustomerReschedule);
        Assert.AreEqual("booking-1", declinedCustomerReschedule);
        Assert.AreEqual("booking-1", reviewedBooking);
        Assert.AreEqual("booking-1", selectedProviderBooking);
        Assert.AreEqual("booking-1", acceptedProviderBooking);
        Assert.AreEqual("booking-1", rejectedProviderBooking);
        Assert.AreEqual("booking-1", requestedProviderReschedule);
        Assert.AreEqual("booking-1", acceptedProviderReschedule);
        Assert.AreEqual("booking-1", declinedProviderReschedule);
        Assert.AreEqual("booking-1", startedProviderBooking);
        Assert.AreEqual("booking-1", evidenceProviderBooking);
        Assert.AreEqual("booking-1", completedProviderBooking);
        Assert.AreEqual("booking-1", selectedAdminBooking);
    }
}
