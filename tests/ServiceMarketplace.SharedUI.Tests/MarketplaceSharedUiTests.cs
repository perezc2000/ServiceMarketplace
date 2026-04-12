using Microsoft.AspNetCore.Components;
using ServiceMarketplace.Contracts.Messaging;
using ServiceMarketplace.Contracts.Marketplace;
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
}
