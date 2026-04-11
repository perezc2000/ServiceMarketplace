using Microsoft.AspNetCore.Components;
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
}
