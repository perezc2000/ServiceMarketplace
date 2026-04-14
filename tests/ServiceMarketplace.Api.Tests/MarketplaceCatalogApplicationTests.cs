using Microsoft.Extensions.Logging.Abstractions;
using ServiceMarketplace.Contracts.Marketplace;
using ServiceMarketplace.Marketplace.Application.Abstractions;
using ServiceMarketplace.Marketplace.Application.UseCases;
using ServiceMarketplace.Marketplace.Domain;

namespace ServiceMarketplace.Api.Tests;

[TestClass]
public sealed class MarketplaceCatalogApplicationTests
{
    [TestMethod]
    public async Task CreateServiceCategoryHandler_RejectsDuplicateSlug()
    {
        var categoryRepository = new InMemoryServiceCategoryRepository();
        var searchRepository = new InMemoryServiceOfferingSearchRepository();
        var offeringRepository = new InMemoryServiceOfferingRepository();
        var createdUtc = DateTime.UtcNow;

        await categoryRepository.SaveAsync(
            ServiceCategory.Create("category-1", "Residential Cleaning", "cleaning", null, "Home", ["cleaning"], 0, createdUtc).Value!,
            CancellationToken.None);

        var handler = new CreateServiceCategoryHandler(categoryRepository, new FrozenTimeProvider(createdUtc.AddMinutes(5)), NullLogger<CreateServiceCategoryHandler>.Instance);

        var result = await handler.HandleAsync(
            new CreateServiceCategoryCommand(new UpsertServiceCategoryRequest("Move-Out Cleaning", "cleaning", null, "Home", ["move-out"], 1)),
            CancellationToken.None);

        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual("marketplace.service_category.slug_conflict", result.Error!.Code);
        Assert.AreEqual(1, (await categoryRepository.ListAllAsync(CancellationToken.None)).Count);
        Assert.AreEqual(0, (await searchRepository.SearchAsync(new ServiceOfferingSearchCriteria(null, null, null, null, null, null, null, false, false, "price_asc", 0, 10), null, CancellationToken.None)).TotalCount);
        Assert.AreEqual(0, (await offeringRepository.ListByCategoryAsync("category-1", CancellationToken.None)).Count);
    }

    [TestMethod]
    public async Task OfferingWorkflow_CreatesActivates_AndSearches_DiscoverableOffering()
    {
        var createdUtc = DateTime.UtcNow;
        var categoryRepository = new InMemoryServiceCategoryRepository();
        var offeringRepository = new InMemoryServiceOfferingRepository();
        var searchRepository = new InMemoryServiceOfferingSearchRepository();
        var category = ServiceCategory.Create("category-1", "Residential Cleaning", "cleaning", null, "Home", ["cleaning"], 0, createdUtc).Value!;
        await categoryRepository.SaveAsync(category, CancellationToken.None);

        var provider = CreateProviderProjection(publiclyVisible: true, isVerified: true, serviceCategoryCodes: ["cleaning"]);
        var createHandler = new CreateServiceOfferingHandler(offeringRepository, categoryRepository, searchRepository, new FrozenTimeProvider(createdUtc), NullLogger<CreateServiceOfferingHandler>.Instance);
        var activateHandler = new ChangeServiceOfferingStatusHandler(offeringRepository, categoryRepository, searchRepository, new FrozenTimeProvider(createdUtc.AddMinutes(15)), NullLogger<ChangeServiceOfferingStatusHandler>.Instance);
        var searchHandler = new SearchServiceOfferingsHandler(searchRepository, NullLogger<SearchServiceOfferingsHandler>.Instance);

        var createResult = await createHandler.HandleAsync(
            new CreateServiceOfferingCommand(
                provider,
                new UpsertServiceOfferingRequest(
                    category.Id,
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
                    ["recurring", "cleaning"])),
            CancellationToken.None);

        Assert.IsTrue(createResult.IsSuccess);
        Assert.AreEqual("Draft", createResult.Value!.Status);

        var activateResult = await activateHandler.HandleAsync(
            new ChangeServiceOfferingStatusCommand(createResult.Value.Id, provider, "active"),
            CancellationToken.None);

        Assert.IsTrue(activateResult.IsSuccess);
        Assert.AreEqual("Active", activateResult.Value!.Status);

        var searchResult = await searchHandler.HandleAsync(
            new SearchServiceOfferingsQuery(new SearchServiceOfferingsRequest("recurring", "cleaning", "CCS-WEST", 50m, 120m, null, null, true, false, "price_asc", 0, 10)),
            CancellationToken.None);

        Assert.IsTrue(searchResult.IsSuccess);
        Assert.AreEqual(1, searchResult.Value!.Items.Length);
        Assert.AreEqual("provider-clean", searchResult.Value.Items[0].ProviderPublicSlug);
        Assert.AreEqual("Recurring home cleaning", searchResult.Value.Items[0].Title);
    }

    [TestMethod]
    public async Task ChangeServiceOfferingStatusHandler_RejectsActivationForInvisibleProvider()
    {
        var createdUtc = DateTime.UtcNow;
        var categoryRepository = new InMemoryServiceCategoryRepository();
        var offeringRepository = new InMemoryServiceOfferingRepository();
        var searchRepository = new InMemoryServiceOfferingSearchRepository();
        var category = ServiceCategory.Create("category-1", "Residential Cleaning", "cleaning", null, "Home", ["cleaning"], 0, createdUtc).Value!;
        await categoryRepository.SaveAsync(category, CancellationToken.None);

        var visibleProvider = CreateProviderProjection(publiclyVisible: true, isVerified: false, serviceCategoryCodes: ["cleaning"]);
        var createHandler = new CreateServiceOfferingHandler(offeringRepository, categoryRepository, searchRepository, new FrozenTimeProvider(createdUtc), NullLogger<CreateServiceOfferingHandler>.Instance);
        var createResult = await createHandler.HandleAsync(
            new CreateServiceOfferingCommand(
                visibleProvider,
                new UpsertServiceOfferingRequest(
                    category.Id,
                    "One-time cleaning",
                    "A single deep-cleaning visit for apartments and family homes with flexible scheduling.",
                    "Fixed",
                    60m,
                    null,
                    null,
                    "USD",
                    90,
                    "ProviderCoverage",
                    "ProviderAvailability",
                    false,
                    false,
                    ["one-time"])),
            CancellationToken.None);

        var invisibleProvider = CreateProviderProjection(publiclyVisible: false, isVerified: false, serviceCategoryCodes: ["cleaning"]);
        var activateHandler = new ChangeServiceOfferingStatusHandler(offeringRepository, categoryRepository, searchRepository, new FrozenTimeProvider(createdUtc.AddMinutes(5)), NullLogger<ChangeServiceOfferingStatusHandler>.Instance);

        var activateResult = await activateHandler.HandleAsync(
            new ChangeServiceOfferingStatusCommand(createResult.Value!.Id, invisibleProvider, "active"),
            CancellationToken.None);

        Assert.IsTrue(activateResult.IsFailure);
        Assert.AreEqual("marketplace.service_offering.provider_not_discoverable", activateResult.Error!.Code);
    }

    [TestMethod]
    public async Task ProviderPublicProfileQuery_Composes_ReadModel_FromSearchDocuments()
    {
        var searchRepository = new InMemoryServiceOfferingSearchRepository();
        var publishedUtc = DateTime.UtcNow;
        await searchRepository.ReplaceAsync(
            new ServiceOfferingSearchDocument(
                "offering-1",
                "provider-1",
                "user-provider-1",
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
                80m,
                80m,
                "USD",
                120,
                ["CCS-WEST"],
                ["Caracas West"],
                [(int)DayOfWeek.Monday],
                ["recurring", "cleaning"],
                false,
                false,
                true,
                ["Verified provider"],
                "Verified provider with visible onboarding signals.",
                30,
                95,
                true,
                publishedUtc,
                publishedUtc),
            CancellationToken.None);

        var handler = new GetMarketplaceProviderPublicProfileHandler(searchRepository);

        var result = await handler.HandleAsync(new GetMarketplaceProviderPublicProfileQuery("provider-clean"), CancellationToken.None);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual("provider-clean", result.Value!.ProviderPublicSlug);
        Assert.AreEqual(1, result.Value.Offerings.Length);
        Assert.AreEqual("Caracas West", result.Value.CoverageZoneDisplayNames[0]);
        Assert.IsNull(result.Value.AverageRating);
        Assert.AreEqual(0, result.Value.TotalReviews);
    }

    [TestMethod]
    public async Task CategoryDeactivation_RemovesOfferingFromPublicDiscovery()
    {
        var createdUtc = DateTime.UtcNow;
        var categoryRepository = new InMemoryServiceCategoryRepository();
        var offeringRepository = new InMemoryServiceOfferingRepository();
        var searchRepository = new InMemoryServiceOfferingSearchRepository();
        var category = ServiceCategory.Create("category-1", "Residential Cleaning", "cleaning", null, "Home", ["cleaning"], 0, createdUtc).Value!;
        await categoryRepository.SaveAsync(category, CancellationToken.None);

        var provider = CreateProviderProjection(publiclyVisible: true, isVerified: true, serviceCategoryCodes: ["cleaning"]);
        var createOfferingHandler = new CreateServiceOfferingHandler(offeringRepository, categoryRepository, searchRepository, new FrozenTimeProvider(createdUtc), NullLogger<CreateServiceOfferingHandler>.Instance);
        var activateOfferingHandler = new ChangeServiceOfferingStatusHandler(offeringRepository, categoryRepository, searchRepository, new FrozenTimeProvider(createdUtc.AddMinutes(5)), NullLogger<ChangeServiceOfferingStatusHandler>.Instance);
        var searchHandler = new SearchServiceOfferingsHandler(searchRepository, NullLogger<SearchServiceOfferingsHandler>.Instance);
        var deactivateCategoryHandler = new SetServiceCategoryActivationHandler(categoryRepository, offeringRepository, searchRepository, new FrozenTimeProvider(createdUtc.AddMinutes(10)), NullLogger<SetServiceCategoryActivationHandler>.Instance);

        var createResult = await createOfferingHandler.HandleAsync(
            new CreateServiceOfferingCommand(
                provider,
                new UpsertServiceOfferingRequest(
                    category.Id,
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
                    ["recurring", "cleaning"])),
            CancellationToken.None);

        Assert.IsTrue(createResult.IsSuccess);

        var activateResult = await activateOfferingHandler.HandleAsync(
            new ChangeServiceOfferingStatusCommand(createResult.Value!.Id, provider, "active"),
            CancellationToken.None);

        Assert.IsTrue(activateResult.IsSuccess);

        var visibleSearch = await searchHandler.HandleAsync(
            new SearchServiceOfferingsQuery(new SearchServiceOfferingsRequest(null, "cleaning", null, null, null, null, null, false, false, "price_asc", 0, 10)),
            CancellationToken.None);

        Assert.AreEqual(1, visibleSearch.Value!.Items.Length);

        var deactivateResult = await deactivateCategoryHandler.HandleAsync(new SetServiceCategoryActivationCommand(category.Id, false), CancellationToken.None);

        Assert.IsTrue(deactivateResult.IsSuccess);
        Assert.IsFalse(deactivateResult.Value!.IsActive);

        var hiddenSearch = await searchHandler.HandleAsync(
            new SearchServiceOfferingsQuery(new SearchServiceOfferingsRequest(null, "cleaning", null, null, null, null, null, false, false, "price_asc", 0, 10)),
            CancellationToken.None);

        Assert.AreEqual(0, hiddenSearch.Value!.Items.Length);
    }

    [TestMethod]
    public async Task SearchServiceOfferingsHandler_Applies_ReputationFilteredProviderSet_With_Coherent_TotalCount()
    {
        var searchRepository = new InMemoryServiceOfferingSearchRepository();
        var publishedUtc = DateTime.UtcNow;

        await searchRepository.ReplaceAsync(
            new ServiceOfferingSearchDocument(
                "offering-1",
                "provider-1",
                "user-provider-1",
                "provider-profile-1",
                "provider-one",
                "Provider One",
                "Provider One LLC",
                "category-1",
                "cleaning",
                "Residential Cleaning",
                "Standard cleaning",
                "Regular cleaning service.",
                "Fixed",
                80m,
                null,
                null,
                80m,
                80m,
                "USD",
                120,
                ["CCS-WEST"],
                ["Caracas West"],
                [(int)DayOfWeek.Monday],
                ["cleaning"],
                false,
                false,
                true,
                ["Verified provider"],
                "Trusted provider.",
                30,
                95,
                true,
                publishedUtc,
                publishedUtc),
            CancellationToken.None);

        await searchRepository.ReplaceAsync(
            new ServiceOfferingSearchDocument(
                "offering-2",
                "provider-2",
                "user-provider-2",
                "provider-profile-2",
                "provider-two",
                "Provider Two",
                "Provider Two LLC",
                "category-1",
                "cleaning",
                "Residential Cleaning",
                "Deep cleaning",
                "Deep cleaning service.",
                "Fixed",
                140m,
                null,
                null,
                140m,
                140m,
                "USD",
                180,
                ["CCS-WEST"],
                ["Caracas West"],
                [(int)DayOfWeek.Tuesday],
                ["deep-cleaning"],
                false,
                false,
                true,
                ["Verified provider"],
                "Trusted provider.",
                45,
                97,
                true,
                publishedUtc,
                publishedUtc),
            CancellationToken.None);

        var handler = new SearchServiceOfferingsHandler(searchRepository, NullLogger<SearchServiceOfferingsHandler>.Instance);

        var result = await handler.HandleAsync(
            new SearchServiceOfferingsQuery(
                new SearchServiceOfferingsRequest(null, "cleaning", "CCS-WEST", null, null, null, 4.5m, false, false, "price_asc", 0, 10),
                ["provider-2"]),
            CancellationToken.None);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(1, result.Value!.TotalCount);
        Assert.AreEqual(1, result.Value.Items.Length);
        Assert.AreEqual("provider-2", result.Value.Items[0].ProviderId);
        Assert.IsNull(result.Value.Items[0].AverageRating);
        Assert.AreEqual(0, result.Value.Items[0].TotalReviews);
    }

    private static ProviderDiscoveryProjection CreateProviderProjection(bool publiclyVisible, bool isVerified, IReadOnlyCollection<string> serviceCategoryCodes)
        => new(
            "provider-1",
            "user-1",
            "provider-clean",
            "Provider Clean",
            "Provider Clean LLC",
            serviceCategoryCodes,
            [new ProviderCoverageSnapshot("CCS-WEST", "Caracas West")],
            [(int)DayOfWeek.Monday, (int)DayOfWeek.Wednesday],
            isVerified ? ["Verified provider"] : ["Documents uploaded"],
            publiclyVisible ? "Provider profile is visible." : "Provider profile is still private.",
            isVerified,
            publiclyVisible);

    private sealed class FrozenTimeProvider(DateTime utcNow) : TimeProvider
    {
        private readonly DateTimeOffset now = new(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc));
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class InMemoryServiceCategoryRepository : IServiceCategoryRepository
    {
        private readonly Dictionary<string, ServiceCategory> categories = new(StringComparer.OrdinalIgnoreCase);

        public Task<ServiceCategory?> GetByIdAsync(string categoryId, CancellationToken cancellationToken)
            => Task.FromResult(categories.GetValueOrDefault(categoryId));

        public Task<ServiceCategory?> GetBySlugAsync(string slug, CancellationToken cancellationToken)
            => Task.FromResult(categories.Values.FirstOrDefault(category => string.Equals(category.Slug, slug.Trim(), StringComparison.OrdinalIgnoreCase)));

        public Task<IReadOnlyList<ServiceCategory>> ListAllAsync(CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<ServiceCategory>>(categories.Values.OrderBy(category => category.SortOrder).ToArray());

        public Task<IReadOnlyList<ServiceCategory>> ListActiveAsync(CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<ServiceCategory>>(categories.Values.Where(category => category.IsActive).OrderBy(category => category.SortOrder).ToArray());

        public Task SaveAsync(ServiceCategory category, CancellationToken cancellationToken)
        {
            categories[category.Id] = category;
            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryServiceOfferingRepository : IServiceOfferingRepository
    {
        private readonly Dictionary<string, ServiceOffering> offerings = new(StringComparer.OrdinalIgnoreCase);

        public Task<ServiceOffering?> GetByIdAsync(string offeringId, CancellationToken cancellationToken)
            => Task.FromResult(offerings.GetValueOrDefault(offeringId));

        public Task<IReadOnlyList<ServiceOffering>> ListByProviderAsync(string providerId, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<ServiceOffering>>(offerings.Values.Where(offering => string.Equals(offering.ProviderId, providerId, StringComparison.OrdinalIgnoreCase)).OrderByDescending(offering => offering.UpdatedUtc).ToArray());

        public Task<IReadOnlyList<ServiceOffering>> ListByCategoryAsync(string categoryId, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<ServiceOffering>>(offerings.Values.Where(offering => string.Equals(offering.CategoryId, categoryId, StringComparison.OrdinalIgnoreCase)).OrderByDescending(offering => offering.UpdatedUtc).ToArray());

        public Task SaveAsync(ServiceOffering offering, CancellationToken cancellationToken)
        {
            offerings[offering.Id] = offering;
            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryServiceOfferingSearchRepository : IServiceOfferingSearchRepository
    {
        private readonly Dictionary<string, ServiceOfferingSearchDocument> documents = new(StringComparer.OrdinalIgnoreCase);

        public Task<ServiceOfferingSearchResult> SearchAsync(ServiceOfferingSearchCriteria criteria, IReadOnlyCollection<string>? providerIds, CancellationToken cancellationToken)
        {
            IEnumerable<ServiceOfferingSearchDocument> query = documents.Values.Where(document => document.Searchable);

            if (!string.IsNullOrWhiteSpace(criteria.Query))
            {
                query = query.Where(document =>
                    document.Title.Contains(criteria.Query, StringComparison.OrdinalIgnoreCase)
                    || document.Description.Contains(criteria.Query, StringComparison.OrdinalIgnoreCase)
                    || document.ProviderDisplayName.Contains(criteria.Query, StringComparison.OrdinalIgnoreCase)
                    || document.SearchTags.Any(tag => tag.Contains(criteria.Query, StringComparison.OrdinalIgnoreCase)));
            }

            if (!string.IsNullOrWhiteSpace(criteria.CategorySlug))
            {
                query = query.Where(document => string.Equals(document.CategorySlug, criteria.CategorySlug, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(criteria.CoverageZoneCode))
            {
                query = query.Where(document => document.CoverageZoneCodes.Contains(criteria.CoverageZoneCode, StringComparer.OrdinalIgnoreCase));
            }

            if (criteria.MinimumPrice.HasValue)
            {
                query = query.Where(document => !document.PriceCeiling.HasValue || document.PriceCeiling.Value >= criteria.MinimumPrice.Value);
            }

            if (criteria.MaximumPrice.HasValue)
            {
                query = query.Where(document => !document.PriceFloor.HasValue || document.PriceFloor.Value <= criteria.MaximumPrice.Value);
            }

            if (criteria.AvailabilityDayOfWeek.HasValue)
            {
                query = query.Where(document => document.AvailableDayOfWeeks.Contains(criteria.AvailabilityDayOfWeek.Value));
            }

            if (criteria.VerifiedOnly)
            {
                query = query.Where(document => document.IsVerified);
            }

            if (criteria.InstantBookOnly)
            {
                query = query.Where(document => document.InstantBookEligible);
            }

            if (providerIds is not null)
            {
                var providerLookup = providerIds
                    .Where(providerId => !string.IsNullOrWhiteSpace(providerId))
                    .Select(providerId => providerId.Trim())
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                query = providerLookup.Count == 0
                    ? Array.Empty<ServiceOfferingSearchDocument>()
                    : query.Where(document => providerLookup.Contains(document.ProviderId));
            }

            query = criteria.SortBy switch
            {
                "price_desc" => query.OrderByDescending(document => document.PriceFloor).ThenBy(document => document.ProviderDisplayName, StringComparer.OrdinalIgnoreCase),
                "newest" => query.OrderByDescending(document => document.PublishedUtc).ThenByDescending(document => document.UpdatedUtc),
                _ => query.OrderBy(document => document.PriceFloor).ThenBy(document => document.ProviderDisplayName, StringComparer.OrdinalIgnoreCase)
            };

            var items = query.Skip(criteria.Skip).Take(criteria.Take).ToArray();
            return Task.FromResult(new ServiceOfferingSearchResult(items, query.LongCount()));
        }

        public Task<IReadOnlyList<string>> ListMatchingProviderIdsAsync(ServiceOfferingSearchCriteria criteria, CancellationToken cancellationToken)
        {
            IEnumerable<ServiceOfferingSearchDocument> query = documents.Values.Where(document => document.Searchable);

            if (!string.IsNullOrWhiteSpace(criteria.Query))
            {
                query = query.Where(document =>
                    document.Title.Contains(criteria.Query, StringComparison.OrdinalIgnoreCase)
                    || document.Description.Contains(criteria.Query, StringComparison.OrdinalIgnoreCase)
                    || document.ProviderDisplayName.Contains(criteria.Query, StringComparison.OrdinalIgnoreCase)
                    || document.SearchTags.Any(tag => tag.Contains(criteria.Query, StringComparison.OrdinalIgnoreCase)));
            }

            if (!string.IsNullOrWhiteSpace(criteria.CategorySlug))
            {
                query = query.Where(document => string.Equals(document.CategorySlug, criteria.CategorySlug, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(criteria.CoverageZoneCode))
            {
                query = query.Where(document => document.CoverageZoneCodes.Contains(criteria.CoverageZoneCode, StringComparer.OrdinalIgnoreCase));
            }

            if (criteria.MinimumPrice.HasValue)
            {
                query = query.Where(document => !document.PriceCeiling.HasValue || document.PriceCeiling.Value >= criteria.MinimumPrice.Value);
            }

            if (criteria.MaximumPrice.HasValue)
            {
                query = query.Where(document => !document.PriceFloor.HasValue || document.PriceFloor.Value <= criteria.MaximumPrice.Value);
            }

            if (criteria.AvailabilityDayOfWeek.HasValue)
            {
                query = query.Where(document => document.AvailableDayOfWeeks.Contains(criteria.AvailabilityDayOfWeek.Value));
            }

            if (criteria.VerifiedOnly)
            {
                query = query.Where(document => document.IsVerified);
            }

            if (criteria.InstantBookOnly)
            {
                query = query.Where(document => document.InstantBookEligible);
            }

            return Task.FromResult<IReadOnlyList<string>>(query
                .Select(document => document.ProviderId)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray());
        }

        public Task<ServiceOfferingSearchDocument?> GetByOfferingIdAsync(string offeringId, CancellationToken cancellationToken)
            => Task.FromResult(documents.GetValueOrDefault(offeringId));

        public Task<IReadOnlyList<ServiceOfferingSearchDocument>> ListByProviderPublicSlugAsync(string providerPublicSlug, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<ServiceOfferingSearchDocument>>(documents.Values.Where(document => string.Equals(document.ProviderPublicSlug, providerPublicSlug, StringComparison.OrdinalIgnoreCase) && document.Searchable).OrderBy(document => document.Title, StringComparer.OrdinalIgnoreCase).ToArray());

        public Task<IReadOnlyList<ServiceOfferingSearchDocument>> ListByProviderIdsAsync(IEnumerable<string> providerIds, CancellationToken cancellationToken)
        {
            var lookup = providerIds
                .Where(providerId => !string.IsNullOrWhiteSpace(providerId))
                .Select(providerId => providerId.Trim())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            return Task.FromResult<IReadOnlyList<ServiceOfferingSearchDocument>>(documents.Values
                .Where(document => lookup.Contains(document.ProviderId))
                .OrderBy(document => document.ProviderDisplayName, StringComparer.OrdinalIgnoreCase)
                .ToArray());
        }

        public Task<IReadOnlyList<ProviderQuoteRoutingCandidate>> ListQuoteRoutingCandidatesAsync(string categoryId, string coverageZoneCode, int take, CancellationToken cancellationToken)
        {
            var items = documents.Values
                .Where(document => document.Searchable
                    && document.QuoteRequired
                    && string.Equals(document.CategoryId, categoryId, StringComparison.OrdinalIgnoreCase)
                    && document.CoverageZoneCodes.Contains(coverageZoneCode, StringComparer.OrdinalIgnoreCase))
                .GroupBy(document => document.ProviderId, StringComparer.OrdinalIgnoreCase)
                .Select(group => group.First())
                .OrderByDescending(document => document.IsVerified)
                .ThenBy(document => document.ProviderDisplayName, StringComparer.OrdinalIgnoreCase)
                .Take(Math.Max(1, take))
                .Select(document => new ProviderQuoteRoutingCandidate(
                    document.ProviderId,
                    document.ProviderUserId,
                    document.ProviderPublicSlug,
                    document.ProviderDisplayName,
                    document.ProviderBusinessName,
                    document.IsVerified,
                    document.CustomerVisibleTrustSummary,
                    document.TrustBadges,
                    document.CoverageZoneCodes))
                .ToArray();

            return Task.FromResult<IReadOnlyList<ProviderQuoteRoutingCandidate>>(items);
        }

        public Task ReplaceAsync(ServiceOfferingSearchDocument document, CancellationToken cancellationToken)
        {
            documents[document.OfferingId] = document;
            return Task.CompletedTask;
        }

        public Task ReplaceManyAsync(IEnumerable<ServiceOfferingSearchDocument> documents, CancellationToken cancellationToken)
        {
            foreach (var document in documents)
            {
                this.documents[document.OfferingId] = document;
            }

            return Task.CompletedTask;
        }

        public Task DeleteAsync(string offeringId, CancellationToken cancellationToken)
        {
            documents.Remove(offeringId);
            return Task.CompletedTask;
        }
    }
}
