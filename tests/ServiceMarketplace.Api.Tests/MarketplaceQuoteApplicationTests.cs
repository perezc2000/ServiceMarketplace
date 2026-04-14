using Microsoft.Extensions.Logging.Abstractions;
using ServiceMarketplace.Contracts.Booking;
using ServiceMarketplace.Contracts.Marketplace;
using ServiceMarketplace.Marketplace.Application.Abstractions;
using ServiceMarketplace.Marketplace.Application.UseCases;
using ServiceMarketplace.Marketplace.Domain;
using ServiceMarketplace.SharedKernel.Primitives;
using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.Api.Tests;

[TestClass]
public sealed class MarketplaceQuoteApplicationTests
{
    [TestMethod]
    public async Task CreateCustomerQuoteRequestHandler_ReplaysIdempotently()
    {
        var utcNow = DateTime.SpecifyKind(new DateTime(2026, 4, 11, 9, 0, 0), DateTimeKind.Utc);
        var categoryRepository = new InMemoryServiceCategoryRepository();
        var offeringRepository = new InMemoryServiceOfferingRepository();
        var searchRepository = new InMemoryServiceOfferingSearchRepository();
        var quoteRequestRepository = new InMemoryQuoteRequestRepository();
        var category = ServiceCategory.Create("category-1", "Residential Cleaning", "cleaning", null, "Home", ["cleaning"], 0, utcNow).Value!;
        await categoryRepository.SaveAsync(category, CancellationToken.None);
        await searchRepository.ReplaceAsync(
            CreateSearchDocument("offering-1", "provider-1", "user-provider-1", category.Id, category.Slug, true, true),
            CancellationToken.None);

        var handler = new CreateCustomerQuoteRequestHandler(
            categoryRepository,
            offeringRepository,
            searchRepository,
            quoteRequestRepository,
            new FrozenTimeProvider(utcNow),
            NullLogger<CreateCustomerQuoteRequestHandler>.Instance);

        var command = new CreateCustomerQuoteRequestCommand(
            new CustomerMarketplaceActor("user-customer-1", "customer-1"),
            new CreateQuoteRequestRequest(
                category.Id,
                null,
                "CCS-WEST",
                utcNow.AddDays(1),
                utcNow.AddDays(1).AddHours(2),
                "Need a recurring residential cleaning visit for a two-bedroom apartment next week.",
                "Standard",
                50m,
                120m,
                "USD",
                [],
                [],
                "request-key-1"));

        var first = await handler.HandleAsync(command, CancellationToken.None);
        var second = await handler.HandleAsync(command, CancellationToken.None);

        Assert.IsTrue(first.IsSuccess);
        Assert.IsTrue(second.IsSuccess);
        Assert.AreEqual(first.Value!.Id, second.Value!.Id);
        Assert.AreEqual(1, quoteRequestRepository.Count);
        CollectionAssert.AreEqual(new[] { "provider-1" }, first.Value.RequestedProviderIds);
    }

    [TestMethod]
    public async Task CreateCustomerQuoteRequestHandler_WithOfferingId_RoutesOnlyToOfferingProvider()
    {
        var utcNow = DateTime.SpecifyKind(new DateTime(2026, 4, 11, 9, 0, 0), DateTimeKind.Utc);
        var categoryRepository = new InMemoryServiceCategoryRepository();
        var offeringRepository = new InMemoryServiceOfferingRepository();
        var searchRepository = new InMemoryServiceOfferingSearchRepository();
        var quoteRequestRepository = new InMemoryQuoteRequestRepository();
        var category = ServiceCategory.Create("category-1", "Residential Cleaning", "cleaning", null, "Home", ["cleaning"], 0, utcNow).Value!;
        await categoryRepository.SaveAsync(category, CancellationToken.None);
        await offeringRepository.SaveAsync(
            ServiceOffering.Create(
                "offering-1",
                "provider-1",
                category.Id,
                "Recurring home cleaning",
                "Weekly recurring residential cleaning with kitchen, bathroom, and floor care included.",
                ServiceOfferingPricingModel.Fixed,
                80m,
                null,
                null,
                "USD",
                120,
                ZoneApplicabilityMode.ProviderCoverage,
                AvailabilityApplicabilityMode.ProviderAvailability,
                false,
                true,
                ["recurring"],
                utcNow).Value!,
            CancellationToken.None);

        await searchRepository.ReplaceManyAsync(
            [
                CreateSearchDocument("offering-1", "provider-1", "user-provider-1", category.Id, category.Slug, true, true),
                CreateSearchDocument("offering-2", "provider-2", "user-provider-2", category.Id, category.Slug, true, true, providerPublicSlug: "provider-clean-2", providerDisplayName: "Provider Clean 2")
            ],
            CancellationToken.None);

        var handler = new CreateCustomerQuoteRequestHandler(
            categoryRepository,
            offeringRepository,
            searchRepository,
            quoteRequestRepository,
            new FrozenTimeProvider(utcNow),
            NullLogger<CreateCustomerQuoteRequestHandler>.Instance);

        var result = await handler.HandleAsync(
            new CreateCustomerQuoteRequestCommand(
                new CustomerMarketplaceActor("user-customer-1", "customer-1"),
                new CreateQuoteRequestRequest(
                    category.Id,
                    "offering-1",
                    "CCS-WEST",
                    utcNow.AddDays(1),
                    utcNow.AddDays(1).AddHours(2),
                    "Need a recurring residential cleaning visit for a two-bedroom apartment next week.",
                    "Standard",
                    50m,
                    120m,
                    "USD",
                    [],
                    [],
                    "request-key-offering-1")),
            CancellationToken.None);

        Assert.IsTrue(result.IsSuccess);
        CollectionAssert.AreEqual(new[] { "provider-1" }, result.Value!.RequestedProviderIds);
    }

    [TestMethod]
    public async Task SubmitProviderQuoteHandler_ReplaysIdempotently()
    {
        var utcNow = DateTime.SpecifyKind(new DateTime(2026, 4, 11, 9, 0, 0), DateTimeKind.Utc);
        var categoryRepository = new InMemoryServiceCategoryRepository();
        var searchRepository = new InMemoryServiceOfferingSearchRepository();
        var quoteRequestRepository = new InMemoryQuoteRequestRepository();
        var quoteRepository = new InMemoryQuoteRepository();
        var category = ServiceCategory.Create("category-1", "Residential Cleaning", "cleaning", null, "Home", ["cleaning"], 0, utcNow).Value!;
        await categoryRepository.SaveAsync(category, CancellationToken.None);
        await searchRepository.ReplaceAsync(
            CreateSearchDocument("offering-1", "provider-1", "user-provider-1", category.Id, category.Slug, true, true),
            CancellationToken.None);

        var quoteRequest = QuoteRequest.Create(
            "request-1",
            "customer-1",
            "user-customer-1",
            category.Id,
            null,
            "CCS-WEST",
            new UtcDateTimeRange(utcNow.AddDays(1), utcNow.AddDays(1).AddHours(2)),
            "Need a recurring residential cleaning visit for a two-bedroom apartment next week.",
            QuoteRequestUrgency.Standard,
            50m,
            120m,
            "USD",
            "request-key-1",
            ["provider-1"],
            ["user-provider-1"],
            [],
            utcNow,
            utcNow.AddDays(7)).Value!;
        await quoteRequestRepository.SaveAsync(quoteRequest, CancellationToken.None);

        var handler = new SubmitProviderQuoteHandler(
            quoteRequestRepository,
            quoteRepository,
            categoryRepository,
            searchRepository,
            new FrozenTimeProvider(utcNow.AddMinutes(30)),
            NullLogger<SubmitProviderQuoteHandler>.Instance);

        var command = new SubmitProviderQuoteCommand(
            "request-1",
            CreateProviderProjection("provider-1", "user-provider-1", true, true, ["cleaning"]),
            new SubmitProviderQuoteRequest(95m, "USD", utcNow.AddDays(2), utcNow.AddDays(2).AddHours(2), "We can complete this in one visit.", true, "quote-key-1"));

        var first = await handler.HandleAsync(command, CancellationToken.None);
        var second = await handler.HandleAsync(command, CancellationToken.None);

        Assert.IsTrue(first.IsSuccess);
        Assert.IsTrue(second.IsSuccess);
        Assert.AreEqual(first.Value!.QuoteId, second.Value!.QuoteId);
        Assert.AreEqual(1, quoteRepository.Count);
    }

    [TestMethod]
    public async Task AcceptCustomerQuoteHandler_AcceptsSingleQuote_AndCreatesBooking()
    {
        var utcNow = DateTime.SpecifyKind(new DateTime(2026, 4, 11, 9, 0, 0), DateTimeKind.Utc);
        var categoryRepository = new InMemoryServiceCategoryRepository();
        var searchRepository = new InMemoryServiceOfferingSearchRepository();
        var quoteRequestRepository = new InMemoryQuoteRequestRepository();
        var quoteRepository = new InMemoryQuoteRepository();
        var quoteAcceptanceRepository = new InMemoryQuoteAcceptanceRepository();
        var bookingGateway = new InMemoryAcceptedQuoteBookingGateway();
        var category = ServiceCategory.Create("category-1", "Residential Cleaning", "cleaning", null, "Home", ["cleaning"], 0, utcNow).Value!;
        await categoryRepository.SaveAsync(category, CancellationToken.None);
        await searchRepository.ReplaceManyAsync(
            [
                CreateSearchDocument("offering-1", "provider-1", "user-provider-1", category.Id, category.Slug, true, true, providerPublicSlug: "provider-clean-1", providerDisplayName: "Provider Clean 1"),
                CreateSearchDocument("offering-2", "provider-2", "user-provider-2", category.Id, category.Slug, true, true, providerPublicSlug: "provider-clean-2", providerDisplayName: "Provider Clean 2")
            ],
            CancellationToken.None);

        var quoteRequest = QuoteRequest.Create(
            "request-1",
            "customer-1",
            "user-customer-1",
            category.Id,
            null,
            "CCS-WEST",
            new UtcDateTimeRange(utcNow.AddDays(1), utcNow.AddDays(1).AddHours(2)),
            "Need a recurring residential cleaning visit for a two-bedroom apartment next week.",
            QuoteRequestUrgency.Standard,
            50m,
            120m,
            "USD",
            "request-key-1",
            ["provider-1", "provider-2"],
            ["user-provider-1", "user-provider-2"],
            [],
            utcNow,
            utcNow.AddDays(7)).Value!;
        await quoteRequestRepository.SaveAsync(quoteRequest, CancellationToken.None);

        var providerQuoteHandler = new SubmitProviderQuoteHandler(
            quoteRequestRepository,
            quoteRepository,
            categoryRepository,
            searchRepository,
            new FrozenTimeProvider(utcNow.AddMinutes(30)),
            NullLogger<SubmitProviderQuoteHandler>.Instance);

        var firstQuote = await providerQuoteHandler.HandleAsync(
            new SubmitProviderQuoteCommand(
                quoteRequest.Id,
                CreateProviderProjection("provider-1", "user-provider-1", true, true, ["cleaning"]),
                new SubmitProviderQuoteRequest(95m, "USD", utcNow.AddDays(2), utcNow.AddDays(2).AddHours(2), "We can complete this in one visit.", false, "quote-key-1")),
            CancellationToken.None);

        var secondQuote = await providerQuoteHandler.HandleAsync(
            new SubmitProviderQuoteCommand(
                quoteRequest.Id,
                CreateProviderProjection("provider-2", "user-provider-2", true, true, ["cleaning"]),
                new SubmitProviderQuoteRequest(120m, "USD", utcNow.AddDays(3), utcNow.AddDays(3).AddHours(2), "We recommend a longer appointment window.", true, "quote-key-2")),
            CancellationToken.None);

        var acceptHandler = new AcceptCustomerQuoteHandler(
            quoteRequestRepository,
            quoteRepository,
            quoteAcceptanceRepository,
            bookingGateway,
            bookingGateway,
            categoryRepository,
            searchRepository,
            new FrozenTimeProvider(utcNow.AddHours(1)),
            NullLogger<AcceptCustomerQuoteHandler>.Instance);

        var acceptResult = await acceptHandler.HandleAsync(
            new AcceptCustomerQuoteCommand(
                quoteRequest.Id,
                new CustomerMarketplaceActor("user-customer-1", "customer-1"),
                new AcceptQuoteRequest(firstQuote.Value!.QuoteId, "accept-key-1")),
            CancellationToken.None);

        var conflictingAccept = await acceptHandler.HandleAsync(
            new AcceptCustomerQuoteCommand(
                quoteRequest.Id,
                new CustomerMarketplaceActor("user-customer-1", "customer-1"),
                new AcceptQuoteRequest(secondQuote.Value!.QuoteId, "accept-key-2")),
            CancellationToken.None);

        Assert.IsTrue(acceptResult.IsSuccess);
        Assert.AreEqual("CustomerAccepted", acceptResult.Value!.QuoteRequest.Status);
        Assert.IsNotNull(acceptResult.Value.AcceptedBooking);
        Assert.AreEqual(firstQuote.Value.QuoteId, acceptResult.Value.AcceptedBooking!.QuoteId);

        var persistedQuotes = await quoteRepository.ListByQuoteRequestAsync(quoteRequest.Id, CancellationToken.None);
        Assert.AreEqual(QuoteStatus.Accepted, persistedQuotes.Single(item => item.Id == firstQuote.Value.QuoteId).Status);
        Assert.AreEqual(QuoteStatus.Rejected, persistedQuotes.Single(item => item.Id == secondQuote.Value.QuoteId).Status);
        Assert.AreEqual(1, bookingGateway.Count);
        Assert.AreEqual(1, quoteAcceptanceRepository.Count);

        Assert.IsTrue(conflictingAccept.IsFailure);
        Assert.AreEqual("marketplace.quote_request.conflict", conflictingAccept.Error!.Code);
    }

    [TestMethod]
    public async Task AcceptCustomerQuoteHandler_ReplaysAfterBookingSaveFailure_WithoutDuplicatingBooking()
    {
        var utcNow = DateTime.SpecifyKind(new DateTime(2026, 4, 11, 9, 0, 0), DateTimeKind.Utc);
        var categoryRepository = new InMemoryServiceCategoryRepository();
        var searchRepository = new InMemoryServiceOfferingSearchRepository();
        var quoteRequestRepository = new InMemoryQuoteRequestRepository();
        var quoteRepository = new InMemoryQuoteRepository();
        var quoteAcceptanceRepository = new InMemoryQuoteAcceptanceRepository();
        var bookingGateway = new InMemoryAcceptedQuoteBookingGateway { FailNextEnsure = true };
        var category = ServiceCategory.Create("category-1", "Residential Cleaning", "cleaning", null, "Home", ["cleaning"], 0, utcNow).Value!;
        await categoryRepository.SaveAsync(category, CancellationToken.None);
        await searchRepository.ReplaceAsync(
            CreateSearchDocument("offering-1", "provider-1", "user-provider-1", category.Id, category.Slug, true, true),
            CancellationToken.None);

        var quoteRequest = QuoteRequest.Create(
            "request-1",
            "customer-1",
            "user-customer-1",
            category.Id,
            null,
            "CCS-WEST",
            new UtcDateTimeRange(utcNow.AddDays(1), utcNow.AddDays(1).AddHours(2)),
            "Need a recurring residential cleaning visit for a two-bedroom apartment next week.",
            QuoteRequestUrgency.Standard,
            50m,
            120m,
            "USD",
            "request-key-1",
            ["provider-1"],
            ["user-provider-1"],
            [],
            utcNow,
            utcNow.AddDays(7)).Value!;
        await quoteRequestRepository.SaveAsync(quoteRequest, CancellationToken.None);

        var providerQuoteHandler = new SubmitProviderQuoteHandler(
            quoteRequestRepository,
            quoteRepository,
            categoryRepository,
            searchRepository,
            new FrozenTimeProvider(utcNow.AddMinutes(30)),
            NullLogger<SubmitProviderQuoteHandler>.Instance);

        var quote = await providerQuoteHandler.HandleAsync(
            new SubmitProviderQuoteCommand(
                quoteRequest.Id,
                CreateProviderProjection("provider-1", "user-provider-1", true, true, ["cleaning"]),
                new SubmitProviderQuoteRequest(95m, "USD", utcNow.AddDays(2), utcNow.AddDays(2).AddHours(2), "We can complete this in one visit.", false, "quote-key-1")),
            CancellationToken.None);

        var acceptHandler = new AcceptCustomerQuoteHandler(
            quoteRequestRepository,
            quoteRepository,
            quoteAcceptanceRepository,
            bookingGateway,
            bookingGateway,
            categoryRepository,
            searchRepository,
            new FrozenTimeProvider(utcNow.AddHours(1)),
            NullLogger<AcceptCustomerQuoteHandler>.Instance);

        try
        {
            await acceptHandler.HandleAsync(
                new AcceptCustomerQuoteCommand(
                    quoteRequest.Id,
                    new CustomerMarketplaceActor("user-customer-1", "customer-1"),
                    new AcceptQuoteRequest(quote.Value!.QuoteId, "accept-key-replay")),
                CancellationToken.None);
            Assert.Fail("Expected the simulated booking persistence failure to bubble out on the first acceptance attempt.");
        }
        catch (InvalidOperationException exception)
        {
            StringAssert.Contains(exception.Message, "Simulated booking persistence failure");
        }

        var retry = await acceptHandler.HandleAsync(
            new AcceptCustomerQuoteCommand(
                quoteRequest.Id,
                new CustomerMarketplaceActor("user-customer-1", "customer-1"),
                new AcceptQuoteRequest(quote.Value!.QuoteId, "accept-key-replay")),
            CancellationToken.None);

        Assert.IsTrue(retry.IsSuccess);
        Assert.AreEqual(1, quoteAcceptanceRepository.Count);
        Assert.AreEqual(1, bookingGateway.Count);
        Assert.AreEqual(quote.Value.QuoteId, retry.Value!.AcceptedBooking!.QuoteId);
        Assert.AreEqual("PendingCustomerConfirmation", retry.Value.AcceptedBooking.Status);
    }

    private static ProviderDiscoveryProjection CreateProviderProjection(string providerProfileId, string userId, bool publiclyVisible, bool isVerified, IReadOnlyCollection<string> serviceCategoryCodes)
        => new(
            providerProfileId,
            userId,
            providerProfileId,
            $"Provider {providerProfileId}",
            $"Business {providerProfileId}",
            serviceCategoryCodes,
            [new ProviderCoverageSnapshot("CCS-WEST", "Caracas West")],
            [(int)DayOfWeek.Monday, (int)DayOfWeek.Wednesday],
            isVerified ? ["Verified provider"] : ["Documents uploaded"],
            publiclyVisible ? "Provider profile is visible." : "Provider profile is still private.",
            isVerified,
            publiclyVisible);

    private static ServiceOfferingSearchDocument CreateSearchDocument(
        string offeringId,
        string providerId,
        string providerUserId,
        string categoryId,
        string categorySlug,
        bool quoteRequired,
        bool searchable,
        string providerPublicSlug = "provider-clean",
        string providerDisplayName = "Provider Clean")
        => new(
            offeringId,
            providerId,
            providerUserId,
            providerId,
            providerPublicSlug,
            providerDisplayName,
            $"{providerDisplayName} LLC",
            categoryId,
            categorySlug,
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
            quoteRequired,
            true,
            ["Verified provider"],
            "Verified provider with visible onboarding signals.",
            30,
            95,
            searchable,
            DateTime.SpecifyKind(new DateTime(2026, 4, 10, 9, 0, 0), DateTimeKind.Utc),
            DateTime.SpecifyKind(new DateTime(2026, 4, 11, 9, 0, 0), DateTimeKind.Utc));

    private sealed class FrozenTimeProvider(DateTime utcNow) : TimeProvider
    {
        private readonly DateTimeOffset now = new(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc));
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class InMemoryServiceCategoryRepository : IServiceCategoryRepository
    {
        private readonly Dictionary<string, ServiceCategory> categories = new(StringComparer.OrdinalIgnoreCase);
        public Task<ServiceCategory?> GetByIdAsync(string categoryId, CancellationToken cancellationToken) => Task.FromResult(categories.GetValueOrDefault(categoryId));
        public Task<ServiceCategory?> GetBySlugAsync(string slug, CancellationToken cancellationToken) => Task.FromResult(categories.Values.FirstOrDefault(category => string.Equals(category.Slug, slug, StringComparison.OrdinalIgnoreCase)));
        public Task<IReadOnlyList<ServiceCategory>> ListAllAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<ServiceCategory>>(categories.Values.OrderBy(category => category.SortOrder).ToArray());
        public Task<IReadOnlyList<ServiceCategory>> ListActiveAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<ServiceCategory>>(categories.Values.Where(category => category.IsActive).OrderBy(category => category.SortOrder).ToArray());
        public Task SaveAsync(ServiceCategory category, CancellationToken cancellationToken) { categories[category.Id] = category; return Task.CompletedTask; }
    }

    private sealed class InMemoryServiceOfferingRepository : IServiceOfferingRepository
    {
        private readonly Dictionary<string, ServiceOffering> offerings = new(StringComparer.OrdinalIgnoreCase);
        public Task<ServiceOffering?> GetByIdAsync(string offeringId, CancellationToken cancellationToken) => Task.FromResult(offerings.GetValueOrDefault(offeringId));
        public Task<IReadOnlyList<ServiceOffering>> ListByProviderAsync(string providerId, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<ServiceOffering>>(offerings.Values.Where(offering => string.Equals(offering.ProviderId, providerId, StringComparison.OrdinalIgnoreCase)).ToArray());
        public Task<IReadOnlyList<ServiceOffering>> ListByCategoryAsync(string categoryId, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<ServiceOffering>>(offerings.Values.Where(offering => string.Equals(offering.CategoryId, categoryId, StringComparison.OrdinalIgnoreCase)).ToArray());
        public Task SaveAsync(ServiceOffering offering, CancellationToken cancellationToken) { offerings[offering.Id] = offering; return Task.CompletedTask; }
    }

    private sealed class InMemoryServiceOfferingSearchRepository : IServiceOfferingSearchRepository
    {
        private readonly Dictionary<string, ServiceOfferingSearchDocument> documents = new(StringComparer.OrdinalIgnoreCase);
        public Task<ServiceOfferingSearchResult> SearchAsync(ServiceOfferingSearchCriteria criteria, IReadOnlyCollection<string>? providerIds, CancellationToken cancellationToken)
        {
            IEnumerable<ServiceOfferingSearchDocument> query = documents.Values.Where(document => document.Searchable);

            if (providerIds is not null)
            {
                var lookup = providerIds.ToHashSet(StringComparer.OrdinalIgnoreCase);
                query = lookup.Count == 0 ? Array.Empty<ServiceOfferingSearchDocument>() : query.Where(document => lookup.Contains(document.ProviderId));
            }

            return Task.FromResult(new ServiceOfferingSearchResult(query.ToArray(), query.LongCount()));
        }

        public Task<IReadOnlyList<string>> ListMatchingProviderIdsAsync(ServiceOfferingSearchCriteria criteria, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<string>>(documents.Values.Where(document => document.Searchable).Select(document => document.ProviderId).Distinct(StringComparer.OrdinalIgnoreCase).ToArray());

        public Task<ServiceOfferingSearchDocument?> GetByOfferingIdAsync(string offeringId, CancellationToken cancellationToken) => Task.FromResult(documents.GetValueOrDefault(offeringId));
        public Task<IReadOnlyList<ServiceOfferingSearchDocument>> ListByProviderPublicSlugAsync(string providerPublicSlug, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<ServiceOfferingSearchDocument>>(documents.Values.Where(document => string.Equals(document.ProviderPublicSlug, providerPublicSlug, StringComparison.OrdinalIgnoreCase)).ToArray());
        public Task<IReadOnlyList<ServiceOfferingSearchDocument>> ListByProviderIdsAsync(IEnumerable<string> providerIds, CancellationToken cancellationToken)
        {
            var lookup = providerIds.ToHashSet(StringComparer.OrdinalIgnoreCase);
            return Task.FromResult<IReadOnlyList<ServiceOfferingSearchDocument>>(documents.Values.Where(document => lookup.Contains(document.ProviderId)).ToArray());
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
                .Take(take)
                .Select(document => new ProviderQuoteRoutingCandidate(document.ProviderId, document.ProviderUserId, document.ProviderPublicSlug, document.ProviderDisplayName, document.ProviderBusinessName, document.IsVerified, document.CustomerVisibleTrustSummary, document.TrustBadges, document.CoverageZoneCodes))
                .ToArray();

            return Task.FromResult<IReadOnlyList<ProviderQuoteRoutingCandidate>>(items);
        }

        public Task ReplaceAsync(ServiceOfferingSearchDocument document, CancellationToken cancellationToken) { documents[document.OfferingId] = document; return Task.CompletedTask; }
        public Task ReplaceManyAsync(IEnumerable<ServiceOfferingSearchDocument> documents, CancellationToken cancellationToken) { foreach (var document in documents) { this.documents[document.OfferingId] = document; } return Task.CompletedTask; }
        public Task DeleteAsync(string offeringId, CancellationToken cancellationToken) { documents.Remove(offeringId); return Task.CompletedTask; }
    }

    private sealed class InMemoryQuoteRequestRepository : IQuoteRequestRepository
    {
        private readonly Dictionary<string, QuoteRequest> requests = new(StringComparer.OrdinalIgnoreCase);
        public int Count => requests.Count;
        public Task<QuoteRequest?> GetByIdAsync(string quoteRequestId, CancellationToken cancellationToken) => Task.FromResult(requests.GetValueOrDefault(quoteRequestId));
        public Task<QuoteRequest?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken) => Task.FromResult(requests.Values.FirstOrDefault(request => string.Equals(request.IdempotencyKey, idempotencyKey, StringComparison.OrdinalIgnoreCase)));
        public Task<IReadOnlyList<QuoteRequest>> ListForCustomerAsync(string customerId, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<QuoteRequest>>(requests.Values.Where(request => string.Equals(request.CustomerId, customerId, StringComparison.OrdinalIgnoreCase)).ToArray());
        public Task<IReadOnlyList<QuoteRequest>> ListVisibleForProviderAsync(string providerId, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<QuoteRequest>>(requests.Values.Where(request => request.RequestedProviderIds.Contains(providerId, StringComparer.OrdinalIgnoreCase)).ToArray());
        public Task SaveAsync(QuoteRequest quoteRequest, CancellationToken cancellationToken) { requests[quoteRequest.Id] = quoteRequest; return Task.CompletedTask; }
    }

    private sealed class InMemoryQuoteRepository : IQuoteRepository
    {
        private readonly Dictionary<string, Quote> quotes = new(StringComparer.OrdinalIgnoreCase);
        public int Count => quotes.Count;
        public Task<Quote?> GetByIdAsync(string quoteId, CancellationToken cancellationToken) => Task.FromResult(quotes.GetValueOrDefault(quoteId));
        public Task<Quote?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken) => Task.FromResult(quotes.Values.FirstOrDefault(quote => string.Equals(quote.IdempotencyKey, idempotencyKey, StringComparison.OrdinalIgnoreCase)));
        public Task<Quote?> GetByQuoteRequestAndProviderAsync(string quoteRequestId, string providerId, CancellationToken cancellationToken) => Task.FromResult(quotes.Values.FirstOrDefault(quote => string.Equals(quote.QuoteRequestId, quoteRequestId, StringComparison.OrdinalIgnoreCase) && string.Equals(quote.ProviderId, providerId, StringComparison.OrdinalIgnoreCase)));
        public Task<IReadOnlyList<Quote>> ListByQuoteRequestAsync(string quoteRequestId, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<Quote>>(quotes.Values.Where(quote => string.Equals(quote.QuoteRequestId, quoteRequestId, StringComparison.OrdinalIgnoreCase)).OrderBy(quote => quote.SubmittedUtc).ToArray());
        public Task<IReadOnlyList<Quote>> ListForProviderAsync(string providerId, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<Quote>>(quotes.Values.Where(quote => string.Equals(quote.ProviderId, providerId, StringComparison.OrdinalIgnoreCase)).ToArray());
        public Task SaveAsync(Quote quote, CancellationToken cancellationToken) { quotes[quote.Id] = quote; return Task.CompletedTask; }
    }

    private sealed class InMemoryQuoteAcceptanceRepository : IQuoteAcceptanceRepository
    {
        private readonly Dictionary<string, QuoteAcceptance> acceptances = new(StringComparer.OrdinalIgnoreCase);
        public int Count => acceptances.Count;
        public Task<QuoteAcceptance?> GetByQuoteRequestAsync(string quoteRequestId, CancellationToken cancellationToken) => Task.FromResult(acceptances.Values.FirstOrDefault(item => string.Equals(item.QuoteRequestId, quoteRequestId, StringComparison.OrdinalIgnoreCase)));
        public Task<QuoteAcceptance?> GetByQuoteRequestAndIdempotencyKeyAsync(string quoteRequestId, string idempotencyKey, CancellationToken cancellationToken) => Task.FromResult(acceptances.Values.FirstOrDefault(item => string.Equals(item.QuoteRequestId, quoteRequestId, StringComparison.OrdinalIgnoreCase) && string.Equals(item.IdempotencyKey, idempotencyKey, StringComparison.OrdinalIgnoreCase)));
        public Task SaveAsync(QuoteAcceptance acceptance, CancellationToken cancellationToken) { acceptances[acceptance.Id] = acceptance; return Task.CompletedTask; }
    }

    private sealed class InMemoryAcceptedQuoteBookingGateway : IAcceptedQuoteBookingOrchestrator, IAcceptedQuoteBookingLookup
    {
        private readonly Dictionary<string, BookingSummaryResponse> bookingsByQuoteId = new(StringComparer.OrdinalIgnoreCase);
        public bool FailNextEnsure { get; set; }
        public int Count => bookingsByQuoteId.Count;

        public Task<BookingSummaryResponse?> GetAcceptedQuoteBookingAsync(string quoteId, CancellationToken cancellationToken)
            => Task.FromResult(bookingsByQuoteId.GetValueOrDefault(quoteId));

        public Task<Result<BookingSummaryResponse>> EnsureAcceptedQuoteBookingAsync(AcceptedQuoteBookingHandoff handoff, CancellationToken cancellationToken)
        {
            if (bookingsByQuoteId.TryGetValue(handoff.QuoteId, out var existing))
            {
                return Task.FromResult(Result<BookingSummaryResponse>.Success(existing));
            }

            if (FailNextEnsure)
            {
                FailNextEnsure = false;
                throw new InvalidOperationException("Simulated booking persistence failure.");
            }

            var summary = new BookingSummaryResponse(
                handoff.BookingId,
                "AcceptedQuote",
                handoff.QuoteId,
                handoff.QuoteRequestId,
                handoff.OfferingId,
                handoff.CategoryId,
                handoff.ServiceTitle,
                handoff.CustomerId,
                handoff.ProviderId,
                handoff.ProviderPublicSlug,
                handoff.ProviderDisplayName,
                handoff.CoverageZoneCode,
                "PendingCustomerConfirmation",
                handoff.ScheduledStartsAtUtc,
                handoff.ScheduledEndsAtUtc,
                handoff.PriceAmount,
                handoff.Currency,
                handoff.VisitRequired,
                handoff.AcceptedUtc);

            bookingsByQuoteId[handoff.QuoteId] = summary;
            return Task.FromResult(Result<BookingSummaryResponse>.Success(summary));
        }
    }
}
