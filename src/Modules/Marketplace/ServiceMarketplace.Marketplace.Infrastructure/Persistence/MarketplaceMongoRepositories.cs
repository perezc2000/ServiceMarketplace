using Microsoft.Extensions.Options;
using MongoDB.Driver;
using ServiceMarketplace.Marketplace.Application.Abstractions;
using ServiceMarketplace.Marketplace.Domain;
using ServiceMarketplace.SharedKernel.Configuration;
using ServiceMarketplace.SharedKernel.Primitives;

namespace ServiceMarketplace.Marketplace.Infrastructure.Persistence;

public sealed class MongoServiceCategoryRepository(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : IServiceCategoryRepository
{
    private IMongoCollection<ServiceCategoryDocument> Collection => database.GetCollection<ServiceCategoryDocument>(MarketplaceMongoSchema.ServiceCategories(mongoOptions.Value.CollectionPrefix));

    public async Task<ServiceCategory?> GetByIdAsync(string categoryId, CancellationToken cancellationToken)
        => MapOrDefault(await Collection.Find(document => document.Id == categoryId).FirstOrDefaultAsync(cancellationToken));

    public async Task<ServiceCategory?> GetBySlugAsync(string slug, CancellationToken cancellationToken)
        => MapOrDefault(await Collection.Find(document => document.Slug == slug.Trim().ToLowerInvariant()).FirstOrDefaultAsync(cancellationToken));

    public async Task<IReadOnlyList<ServiceCategory>> ListAllAsync(CancellationToken cancellationToken)
        => (await Collection.Find(FilterDefinition<ServiceCategoryDocument>.Empty).SortBy(document => document.SortOrder).ToListAsync(cancellationToken)).Select(Map).ToList();

    public async Task<IReadOnlyList<ServiceCategory>> ListActiveAsync(CancellationToken cancellationToken)
        => (await Collection.Find(document => document.IsActive).SortBy(document => document.SortOrder).ToListAsync(cancellationToken)).Select(Map).ToList();

    public Task SaveAsync(ServiceCategory category, CancellationToken cancellationToken)
        => Collection.ReplaceOneAsync(document => document.Id == category.Id, Map(category), new ReplaceOptions { IsUpsert = true }, cancellationToken);

    private static ServiceCategory? MapOrDefault(ServiceCategoryDocument? document) => document is null ? null : Map(document);

    private static ServiceCategory Map(ServiceCategoryDocument document)
        => ServiceCategory.Rehydrate(document.Id, document.Name, document.Slug, document.ParentCategoryId, document.IsActive, document.Vertical, document.Tags, document.SortOrder, EnsureUtc(document.CreatedUtc), EnsureUtc(document.UpdatedUtc)).Value!;

    private static ServiceCategoryDocument Map(ServiceCategory category)
        => new()
        {
            Id = category.Id,
            Name = category.Name,
            Slug = category.Slug,
            ParentCategoryId = category.ParentCategoryId,
            IsActive = category.IsActive,
            Vertical = category.Vertical,
            Tags = category.Tags.ToList(),
            SortOrder = category.SortOrder,
            CreatedUtc = EnsureUtc(category.CreatedUtc),
            UpdatedUtc = EnsureUtc(category.UpdatedUtc)
        };

    private static DateTime EnsureUtc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}

public sealed class MongoServiceOfferingRepository(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : IServiceOfferingRepository
{
    private IMongoCollection<ServiceOfferingDocument> Collection => database.GetCollection<ServiceOfferingDocument>(MarketplaceMongoSchema.ServiceOfferings(mongoOptions.Value.CollectionPrefix));

    public async Task<ServiceOffering?> GetByIdAsync(string offeringId, CancellationToken cancellationToken)
        => MapOrDefault(await Collection.Find(document => document.Id == offeringId).FirstOrDefaultAsync(cancellationToken));

    public async Task<IReadOnlyList<ServiceOffering>> ListByProviderAsync(string providerId, CancellationToken cancellationToken)
        => (await Collection.Find(document => document.ProviderId == providerId).SortByDescending(document => document.UpdatedUtc).ToListAsync(cancellationToken)).Select(Map).ToList();

    public async Task<IReadOnlyList<ServiceOffering>> ListByCategoryAsync(string categoryId, CancellationToken cancellationToken)
        => (await Collection.Find(document => document.CategoryId == categoryId).SortByDescending(document => document.UpdatedUtc).ToListAsync(cancellationToken)).Select(Map).ToList();

    public Task SaveAsync(ServiceOffering offering, CancellationToken cancellationToken)
        => Collection.ReplaceOneAsync(document => document.Id == offering.Id, Map(offering), new ReplaceOptions { IsUpsert = true }, cancellationToken);

    private static ServiceOffering? MapOrDefault(ServiceOfferingDocument? document) => document is null ? null : Map(document);

    private static ServiceOffering Map(ServiceOfferingDocument document)
        => ServiceOffering.Rehydrate(document.Id, document.ProviderId, document.CategoryId, document.Title, document.Description, document.PricingModel, document.BasePrice, document.MinPrice, document.MaxPrice, document.Currency, document.EstimatedDurationMinutes, document.ZoneApplicabilityMode, document.AvailabilityApplicabilityMode, document.InstantBookEligible, document.QuoteRequired, document.Status, document.SearchTags, EnsureUtc(document.CreatedUtc), EnsureUtc(document.UpdatedUtc), document.PublishedUtc.HasValue ? EnsureUtc(document.PublishedUtc.Value) : null).Value!;

    private static ServiceOfferingDocument Map(ServiceOffering offering)
        => new()
        {
            Id = offering.Id,
            ProviderId = offering.ProviderId,
            CategoryId = offering.CategoryId,
            Title = offering.Title,
            Description = offering.Description,
            PricingModel = offering.PricingModel,
            BasePrice = offering.BasePrice,
            MinPrice = offering.MinPrice,
            MaxPrice = offering.MaxPrice,
            Currency = offering.Currency,
            EstimatedDurationMinutes = offering.EstimatedDurationMinutes,
            ZoneApplicabilityMode = offering.ZoneApplicabilityMode,
            AvailabilityApplicabilityMode = offering.AvailabilityApplicabilityMode,
            InstantBookEligible = offering.InstantBookEligible,
            QuoteRequired = offering.QuoteRequired,
            Status = offering.Status,
            SearchTags = offering.SearchTags.ToList(),
            CreatedUtc = EnsureUtc(offering.CreatedUtc),
            UpdatedUtc = EnsureUtc(offering.UpdatedUtc),
            PublishedUtc = offering.PublishedUtc
        };

    private static DateTime EnsureUtc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}

public sealed class MongoServiceOfferingSearchRepository(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : IServiceOfferingSearchRepository
{
    private IMongoCollection<ServiceOfferingSearchDocumentMongo> Collection => database.GetCollection<ServiceOfferingSearchDocumentMongo>(MarketplaceMongoSchema.ServiceOfferingSearchDocuments(mongoOptions.Value.CollectionPrefix));

    public async Task<ServiceOfferingSearchResult> SearchAsync(ServiceOfferingSearchCriteria criteria, CancellationToken cancellationToken)
    {
        var builder = Builders<ServiceOfferingSearchDocumentMongo>.Filter;
        var filter = builder.Eq(document => document.Searchable, true);

        if (!string.IsNullOrWhiteSpace(criteria.Query))
        {
            filter &= builder.Text(criteria.Query);
        }

        if (!string.IsNullOrWhiteSpace(criteria.CategorySlug))
        {
            filter &= builder.Eq(document => document.CategorySlug, criteria.CategorySlug.Trim().ToLowerInvariant());
        }

        if (!string.IsNullOrWhiteSpace(criteria.CoverageZoneCode))
        {
            filter &= builder.AnyEq(document => document.CoverageZoneCodes, criteria.CoverageZoneCode.Trim().ToUpperInvariant());
        }

        if (criteria.MinimumPrice.HasValue)
        {
            filter &= builder.Gte(document => document.PriceCeiling, criteria.MinimumPrice.Value);
        }

        if (criteria.MaximumPrice.HasValue)
        {
            filter &= builder.Lte(document => document.PriceFloor, criteria.MaximumPrice.Value);
        }

        if (criteria.AvailabilityDayOfWeek.HasValue)
        {
            filter &= builder.AnyEq(document => document.AvailableDayOfWeeks, criteria.AvailabilityDayOfWeek.Value);
        }

        if (criteria.MinimumRating.HasValue)
        {
            filter &= builder.Gte(document => document.AverageRating, criteria.MinimumRating.Value);
        }

        if (criteria.VerifiedOnly)
        {
            filter &= builder.Eq(document => document.IsVerified, true);
        }

        if (criteria.InstantBookOnly)
        {
            filter &= builder.Eq(document => document.InstantBookEligible, true);
        }

        var totalCount = await Collection.CountDocumentsAsync(filter, cancellationToken: cancellationToken);
        var sort = criteria.SortBy switch
        {
            "price_desc" => Builders<ServiceOfferingSearchDocumentMongo>.Sort.Descending(document => document.PriceFloor).Ascending(document => document.ProviderDisplayName),
            "newest" => Builders<ServiceOfferingSearchDocumentMongo>.Sort.Descending(document => document.PublishedUtc).Descending(document => document.UpdatedUtc),
            _ => Builders<ServiceOfferingSearchDocumentMongo>.Sort.Ascending(document => document.PriceFloor).Ascending(document => document.ProviderDisplayName)
        };

        var documents = await Collection.Find(filter).Sort(sort).Skip(criteria.Skip).Limit(criteria.Take).ToListAsync(cancellationToken);
        return new ServiceOfferingSearchResult(documents.Select(Map).ToArray(), totalCount);
    }

    public async Task<ServiceOfferingSearchDocument?> GetByOfferingIdAsync(string offeringId, CancellationToken cancellationToken)
        => MapOrDefault(await Collection.Find(document => document.OfferingId == offeringId).FirstOrDefaultAsync(cancellationToken));

    public async Task<IReadOnlyList<ServiceOfferingSearchDocument>> ListByProviderPublicSlugAsync(string providerPublicSlug, CancellationToken cancellationToken)
        => (await Collection.Find(document => document.ProviderPublicSlug == providerPublicSlug && document.Searchable).SortBy(document => document.Title).ToListAsync(cancellationToken)).Select(Map).ToList();

    public async Task<IReadOnlyList<ServiceOfferingSearchDocument>> ListByProviderIdsAsync(IEnumerable<string> providerIds, CancellationToken cancellationToken)
    {
        var normalizedProviderIds = providerIds
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (normalizedProviderIds.Length == 0)
        {
            return [];
        }

        return (await Collection.Find(document => normalizedProviderIds.Contains(document.ProviderId) && document.Searchable).ToListAsync(cancellationToken))
            .Select(Map)
            .ToList();
    }

    public async Task<IReadOnlyList<ProviderQuoteRoutingCandidate>> ListQuoteRoutingCandidatesAsync(string categoryId, string coverageZoneCode, int take, CancellationToken cancellationToken)
    {
        var documents = await Collection.Find(document =>
                document.CategoryId == categoryId
                && document.Searchable
                && document.QuoteRequired
                && document.CoverageZoneCodes.Contains(coverageZoneCode))
            .SortByDescending(document => document.IsVerified)
            .ThenBy(document => document.ProviderDisplayName)
            .Limit(Math.Max(1, take) * 8)
            .ToListAsync(cancellationToken);

        return documents
            .GroupBy(document => document.ProviderId, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .Take(Math.Max(1, take))
            .Select(document => new ProviderQuoteRoutingCandidate(
                document.ProviderId,
                document.ProviderUserId,
                document.ProviderPublicSlug,
                document.ProviderDisplayName,
                document.ProviderBusinessName,
                document.IsVerified,
                document.CustomerVisibleTrustSummary,
                document.TrustBadges.ToArray(),
                document.CoverageZoneCodes.ToArray()))
            .ToArray();
    }

    public Task ReplaceAsync(ServiceOfferingSearchDocument document, CancellationToken cancellationToken)
        => Collection.ReplaceOneAsync(item => item.OfferingId == document.OfferingId, Map(document), new ReplaceOptions { IsUpsert = true }, cancellationToken);

    public async Task ReplaceManyAsync(IEnumerable<ServiceOfferingSearchDocument> documents, CancellationToken cancellationToken)
    {
        foreach (var document in documents)
        {
            await ReplaceAsync(document, cancellationToken);
        }
    }

    public Task DeleteAsync(string offeringId, CancellationToken cancellationToken)
        => Collection.DeleteOneAsync(document => document.OfferingId == offeringId, cancellationToken);

    private static ServiceOfferingSearchDocument? MapOrDefault(ServiceOfferingSearchDocumentMongo? document) => document is null ? null : Map(document);

    private static ServiceOfferingSearchDocument Map(ServiceOfferingSearchDocumentMongo document)
        => new(
            document.OfferingId,
            document.ProviderId,
            document.ProviderUserId,
            document.ProviderProfileId,
            document.ProviderPublicSlug,
            document.ProviderDisplayName,
            document.ProviderBusinessName,
            document.CategoryId,
            document.CategorySlug,
            document.CategoryName,
            document.Title,
            document.Description,
            document.PricingModel,
            document.BasePrice,
            document.MinPrice,
            document.MaxPrice,
            document.PriceFloor,
            document.PriceCeiling,
            document.Currency,
            document.EstimatedDurationMinutes,
            document.CoverageZoneCodes.ToArray(),
            document.CoverageZoneDisplayNames.ToArray(),
            document.AvailableDayOfWeeks.ToArray(),
            document.SearchTags.ToArray(),
            document.InstantBookEligible,
            document.QuoteRequired,
            document.IsVerified,
            document.TrustBadges.ToArray(),
            document.CustomerVisibleTrustSummary,
            document.AverageRating,
            document.TotalReviews,
            document.AverageResponseMinutes,
            document.ResponseRatePercent,
            document.Searchable,
            EnsureUtc(document.UpdatedUtc),
            document.PublishedUtc.HasValue ? EnsureUtc(document.PublishedUtc.Value) : null);

    private static ServiceOfferingSearchDocumentMongo Map(ServiceOfferingSearchDocument document)
        => new()
        {
            OfferingId = document.OfferingId,
            ProviderId = document.ProviderId,
            ProviderUserId = document.ProviderUserId,
            ProviderProfileId = document.ProviderProfileId,
            ProviderPublicSlug = document.ProviderPublicSlug,
            ProviderDisplayName = document.ProviderDisplayName,
            ProviderBusinessName = document.ProviderBusinessName,
            CategoryId = document.CategoryId,
            CategorySlug = document.CategorySlug,
            CategoryName = document.CategoryName,
            Title = document.Title,
            Description = document.Description,
            PricingModel = document.PricingModel,
            BasePrice = document.BasePrice,
            MinPrice = document.MinPrice,
            MaxPrice = document.MaxPrice,
            PriceFloor = document.PriceFloor,
            PriceCeiling = document.PriceCeiling,
            Currency = document.Currency,
            EstimatedDurationMinutes = document.EstimatedDurationMinutes,
            CoverageZoneCodes = document.CoverageZoneCodes.ToList(),
            CoverageZoneDisplayNames = document.CoverageZoneDisplayNames.ToList(),
            AvailableDayOfWeeks = document.AvailableDayOfWeeks.ToList(),
            SearchTags = document.SearchTags.ToList(),
            InstantBookEligible = document.InstantBookEligible,
            QuoteRequired = document.QuoteRequired,
            IsVerified = document.IsVerified,
            TrustBadges = document.TrustBadges.ToList(),
            CustomerVisibleTrustSummary = document.CustomerVisibleTrustSummary,
            AverageRating = document.AverageRating,
            TotalReviews = document.TotalReviews,
            AverageResponseMinutes = document.AverageResponseMinutes,
            ResponseRatePercent = document.ResponseRatePercent,
            Searchable = document.Searchable,
            UpdatedUtc = EnsureUtc(document.UpdatedUtc),
            PublishedUtc = document.PublishedUtc
        };

    private static DateTime EnsureUtc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}

public sealed class MongoQuoteRequestRepository(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : IQuoteRequestRepository
{
    private IMongoCollection<QuoteRequestDocument> Collection => database.GetCollection<QuoteRequestDocument>(MarketplaceMongoSchema.QuoteRequests(mongoOptions.Value.CollectionPrefix));

    public async Task<QuoteRequest?> GetByIdAsync(string quoteRequestId, CancellationToken cancellationToken)
        => MapOrDefault(await Collection.Find(document => document.Id == quoteRequestId).FirstOrDefaultAsync(cancellationToken));

    public async Task<QuoteRequest?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken)
        => MapOrDefault(await Collection.Find(document => document.IdempotencyKey == idempotencyKey).FirstOrDefaultAsync(cancellationToken));

    public async Task<IReadOnlyList<QuoteRequest>> ListForCustomerAsync(string customerId, CancellationToken cancellationToken)
        => (await Collection.Find(document => document.CustomerId == customerId).SortByDescending(document => document.SubmittedUtc).ToListAsync(cancellationToken)).Select(Map).ToList();

    public async Task<IReadOnlyList<QuoteRequest>> ListVisibleForProviderAsync(string providerId, CancellationToken cancellationToken)
        => (await Collection.Find(Builders<QuoteRequestDocument>.Filter.AnyEq(document => document.RequestedProviderIds, providerId)).SortByDescending(document => document.SubmittedUtc).ToListAsync(cancellationToken)).Select(Map).ToList();

    public Task SaveAsync(QuoteRequest quoteRequest, CancellationToken cancellationToken)
        => Collection.ReplaceOneAsync(document => document.Id == quoteRequest.Id, Map(quoteRequest), new ReplaceOptions { IsUpsert = true }, cancellationToken);

    private static QuoteRequest? MapOrDefault(QuoteRequestDocument? document) => document is null ? null : Map(document);

    private static QuoteRequest Map(QuoteRequestDocument document)
        => QuoteRequest.Rehydrate(
            document.Id,
            document.CustomerId,
            document.CustomerUserId,
            document.CategoryId,
            document.OfferingId,
            document.CoverageZoneCode,
            Map(document.PreferredServiceWindow),
            document.Description,
            document.Urgency,
            document.BudgetMin,
            document.BudgetMax,
            document.Currency,
            document.Status,
            document.IdempotencyKey,
            document.RequestedProviderIds,
            document.RequestedProviderUserIds,
            document.AttachmentStorageKeys,
            EnsureUtc(document.SubmittedUtc),
            EnsureUtc(document.UpdatedUtc),
            document.ExpiresAtUtc.HasValue ? EnsureUtc(document.ExpiresAtUtc.Value) : null,
            document.ClosedUtc.HasValue ? EnsureUtc(document.ClosedUtc.Value) : null,
            document.AcceptedQuoteId).Value!;

    private static QuoteRequestDocument Map(QuoteRequest quoteRequest)
        => new()
        {
            Id = quoteRequest.Id,
            CustomerId = quoteRequest.CustomerId,
            CustomerUserId = quoteRequest.CustomerUserId,
            CategoryId = quoteRequest.CategoryId,
            OfferingId = quoteRequest.OfferingId,
            CoverageZoneCode = quoteRequest.CoverageZoneCode,
            PreferredServiceWindow = Map(quoteRequest.PreferredServiceWindow),
            Description = quoteRequest.Description,
            Urgency = quoteRequest.Urgency,
            BudgetMin = quoteRequest.BudgetMin,
            BudgetMax = quoteRequest.BudgetMax,
            Currency = quoteRequest.Currency,
            Status = quoteRequest.Status,
            IdempotencyKey = quoteRequest.IdempotencyKey,
            RequestedProviderIds = quoteRequest.RequestedProviderIds.ToList(),
            RequestedProviderUserIds = quoteRequest.RequestedProviderUserIds.ToList(),
            AttachmentStorageKeys = quoteRequest.AttachmentStorageKeys.ToList(),
            SubmittedUtc = EnsureUtc(quoteRequest.SubmittedUtc),
            UpdatedUtc = EnsureUtc(quoteRequest.UpdatedUtc),
            ExpiresAtUtc = quoteRequest.ExpiresAtUtc,
            ClosedUtc = quoteRequest.ClosedUtc,
            AcceptedQuoteId = quoteRequest.AcceptedQuoteId
        };

    private static UtcDateTimeRange Map(UtcDateTimeRangeDocument range) => new(EnsureUtc(range.StartsAtUtc), EnsureUtc(range.EndsAtUtc));
    private static UtcDateTimeRangeDocument Map(UtcDateTimeRange range) => new() { StartsAtUtc = EnsureUtc(range.StartsAtUtc), EndsAtUtc = EnsureUtc(range.EndsAtUtc) };
    private static DateTime EnsureUtc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}

public sealed class MongoQuoteRepository(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : IQuoteRepository
{
    private IMongoCollection<QuoteDocument> Collection => database.GetCollection<QuoteDocument>(MarketplaceMongoSchema.Quotes(mongoOptions.Value.CollectionPrefix));

    public async Task<Quote?> GetByIdAsync(string quoteId, CancellationToken cancellationToken)
        => MapOrDefault(await Collection.Find(document => document.Id == quoteId).FirstOrDefaultAsync(cancellationToken));

    public async Task<Quote?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken)
        => MapOrDefault(await Collection.Find(document => document.IdempotencyKey == idempotencyKey).FirstOrDefaultAsync(cancellationToken));

    public async Task<Quote?> GetByQuoteRequestAndProviderAsync(string quoteRequestId, string providerId, CancellationToken cancellationToken)
        => MapOrDefault(await Collection.Find(document => document.QuoteRequestId == quoteRequestId && document.ProviderId == providerId).FirstOrDefaultAsync(cancellationToken));

    public async Task<IReadOnlyList<Quote>> ListByQuoteRequestAsync(string quoteRequestId, CancellationToken cancellationToken)
        => (await Collection.Find(document => document.QuoteRequestId == quoteRequestId).SortByDescending(document => document.SubmittedUtc).ToListAsync(cancellationToken)).Select(Map).ToList();

    public async Task<IReadOnlyList<Quote>> ListForProviderAsync(string providerId, CancellationToken cancellationToken)
        => (await Collection.Find(document => document.ProviderId == providerId).SortByDescending(document => document.SubmittedUtc).ToListAsync(cancellationToken)).Select(Map).ToList();

    public Task SaveAsync(Quote quote, CancellationToken cancellationToken)
        => Collection.ReplaceOneAsync(document => document.Id == quote.Id, Map(quote), new ReplaceOptions { IsUpsert = true }, cancellationToken);

    private static Quote? MapOrDefault(QuoteDocument? document) => document is null ? null : Map(document);

    private static Quote Map(QuoteDocument document)
        => Quote.Rehydrate(
            document.Id,
            document.QuoteRequestId,
            document.ProviderId,
            document.ProviderUserId,
            document.CustomerId,
            document.CustomerUserId,
            Map(document.PriceEstimate),
            Map(document.TimelineEstimate),
            document.Notes,
            document.VisitRequired,
            document.Status,
            document.IdempotencyKey,
            EnsureUtc(document.SubmittedUtc),
            EnsureUtc(document.UpdatedUtc),
            document.AcceptedUtc.HasValue ? EnsureUtc(document.AcceptedUtc.Value) : null,
            document.RejectedUtc.HasValue ? EnsureUtc(document.RejectedUtc.Value) : null).Value!;

    private static QuoteDocument Map(Quote quote)
        => new()
        {
            Id = quote.Id,
            QuoteRequestId = quote.QuoteRequestId,
            ProviderId = quote.ProviderId,
            ProviderUserId = quote.ProviderUserId,
            CustomerId = quote.CustomerId,
            CustomerUserId = quote.CustomerUserId,
            PriceEstimate = Map(quote.PriceEstimate),
            TimelineEstimate = Map(quote.TimelineEstimate),
            Notes = quote.Notes,
            VisitRequired = quote.VisitRequired,
            Status = quote.Status,
            IdempotencyKey = quote.IdempotencyKey,
            SubmittedUtc = EnsureUtc(quote.SubmittedUtc),
            UpdatedUtc = EnsureUtc(quote.UpdatedUtc),
            AcceptedUtc = quote.AcceptedUtc,
            RejectedUtc = quote.RejectedUtc
        };

    private static Money Map(MoneyDocument money) => new(money.Amount, money.Currency);
    private static MoneyDocument Map(Money money) => new() { Amount = money.Amount, Currency = money.Currency };
    private static UtcDateTimeRange Map(UtcDateTimeRangeDocument range) => new(EnsureUtc(range.StartsAtUtc), EnsureUtc(range.EndsAtUtc));
    private static UtcDateTimeRangeDocument Map(UtcDateTimeRange range) => new() { StartsAtUtc = EnsureUtc(range.StartsAtUtc), EndsAtUtc = EnsureUtc(range.EndsAtUtc) };
    private static DateTime EnsureUtc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}

public sealed class MongoQuoteAcceptanceRepository(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : IQuoteAcceptanceRepository
{
    private IMongoCollection<QuoteAcceptanceDocument> Collection => database.GetCollection<QuoteAcceptanceDocument>(MarketplaceMongoSchema.QuoteAcceptances(mongoOptions.Value.CollectionPrefix));

    public async Task<QuoteAcceptance?> GetByQuoteRequestAsync(string quoteRequestId, CancellationToken cancellationToken)
        => MapOrDefault(await Collection.Find(document => document.QuoteRequestId == quoteRequestId).FirstOrDefaultAsync(cancellationToken));

    public async Task<QuoteAcceptance?> GetByQuoteRequestAndIdempotencyKeyAsync(string quoteRequestId, string idempotencyKey, CancellationToken cancellationToken)
        => MapOrDefault(await Collection.Find(document => document.QuoteRequestId == quoteRequestId && document.IdempotencyKey == idempotencyKey).FirstOrDefaultAsync(cancellationToken));

    public Task SaveAsync(QuoteAcceptance acceptance, CancellationToken cancellationToken)
        => Collection.ReplaceOneAsync(document => document.Id == acceptance.Id, Map(acceptance), new ReplaceOptions { IsUpsert = true }, cancellationToken);

    private static QuoteAcceptance? MapOrDefault(QuoteAcceptanceDocument? document) => document is null ? null : Map(document);

    private static QuoteAcceptance Map(QuoteAcceptanceDocument document)
        => QuoteAcceptance.Rehydrate(
            document.Id,
            document.QuoteRequestId,
            document.QuoteId,
            document.CustomerId,
            document.BookingId,
            document.IdempotencyKey,
            EnsureUtc(document.CreatedUtc)).Value!;

    private static QuoteAcceptanceDocument Map(QuoteAcceptance acceptance)
        => new()
        {
            Id = acceptance.Id,
            QuoteRequestId = acceptance.QuoteRequestId,
            CustomerId = acceptance.CustomerId,
            QuoteId = acceptance.QuoteId,
            BookingId = acceptance.BookingId,
            IdempotencyKey = acceptance.IdempotencyKey,
            CreatedUtc = EnsureUtc(acceptance.CreatedUtc)
        };

    private static DateTime EnsureUtc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}

public sealed class MongoBookingRepository(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : IBookingRepository
{
    private IMongoCollection<BookingDocument> Collection => database.GetCollection<BookingDocument>(MarketplaceMongoSchema.Bookings(mongoOptions.Value.CollectionPrefix));

    public async Task<Booking?> GetByIdAsync(string bookingId, CancellationToken cancellationToken)
        => MapOrDefault(await Collection.Find(document => document.Id == bookingId).FirstOrDefaultAsync(cancellationToken));

    public async Task<Booking?> GetByQuoteIdAsync(string quoteId, CancellationToken cancellationToken)
        => MapOrDefault(await Collection.Find(document => document.QuoteId == quoteId).FirstOrDefaultAsync(cancellationToken));

    public async Task<Booking?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken)
        => MapOrDefault(await Collection.Find(document => document.IdempotencyKey == idempotencyKey).FirstOrDefaultAsync(cancellationToken));

    public Task SaveAsync(Booking booking, CancellationToken cancellationToken)
        => Collection.ReplaceOneAsync(document => document.Id == booking.Id, Map(booking), new ReplaceOptions { IsUpsert = true }, cancellationToken);

    private static Booking? MapOrDefault(BookingDocument? document) => document is null ? null : Map(document);

    private static Booking Map(BookingDocument document)
        => Booking.Rehydrate(
            document.Id,
            document.QuoteId,
            document.QuoteRequestId,
            document.CustomerId,
            document.ProviderId,
            Map(document.ScheduledWindow),
            document.Status,
            EnsureUtc(document.CreatedUtc),
            document.IdempotencyKey).Value!;

    private static BookingDocument Map(Booking booking)
        => new()
        {
            Id = booking.Id,
            QuoteId = booking.QuoteId,
            QuoteRequestId = booking.QuoteRequestId,
            CustomerId = booking.CustomerId,
            ProviderId = booking.ProviderId,
            ScheduledWindow = Map(booking.ScheduledWindow),
            Status = booking.Status,
            CreatedUtc = EnsureUtc(booking.CreatedUtc),
            IdempotencyKey = booking.IdempotencyKey
        };

    private static UtcDateTimeRange Map(UtcDateTimeRangeDocument range) => new(EnsureUtc(range.StartsAtUtc), EnsureUtc(range.EndsAtUtc));
    private static UtcDateTimeRangeDocument Map(UtcDateTimeRange range) => new() { StartsAtUtc = EnsureUtc(range.StartsAtUtc), EndsAtUtc = EnsureUtc(range.EndsAtUtc) };
    private static DateTime EnsureUtc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}

public sealed class MongoReviewRepository(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : IReviewRepository
{
    private IMongoCollection<ReviewDocument> Collection => database.GetCollection<ReviewDocument>(MarketplaceMongoSchema.Reviews(mongoOptions.Value.CollectionPrefix));

    public async Task<Review?> GetByBookingIdAsync(string bookingId, CancellationToken cancellationToken)
        => MapOrDefault(await Collection.Find(document => document.BookingId == bookingId).FirstOrDefaultAsync(cancellationToken));

    public async Task<IReadOnlyList<Review>> ListPublishedForProviderAsync(string providerId, int take, CancellationToken cancellationToken)
        => (await Collection.Find(document => document.ProviderId == providerId && document.Status == ReviewStatus.Published).SortByDescending(document => document.PublishedUtc).Limit(Math.Max(1, take)).ToListAsync(cancellationToken)).Select(Map).ToList();

    public Task SaveAsync(Review review, CancellationToken cancellationToken)
        => Collection.ReplaceOneAsync(document => document.Id == review.Id, Map(review), new ReplaceOptions { IsUpsert = true }, cancellationToken);

    private static Review? MapOrDefault(ReviewDocument? document) => document is null ? null : Map(document);

    private static Review Map(ReviewDocument document)
    {
        var result = Review.Create(document.Id, document.BookingId, document.CustomerId, document.ProviderId, document.Rating, document.Comment, EnsureUtc(document.CreatedUtc));
        var review = result.Value!;
        if (document.Status == ReviewStatus.Published && document.PublishedUtc.HasValue) review.Publish(EnsureUtc(document.PublishedUtc.Value));
        if (document.Status == ReviewStatus.Hidden) review.Hide(EnsureUtc(document.PublishedUtc ?? document.CreatedUtc));
        return review;
    }

    private static ReviewDocument Map(Review review)
        => new()
        {
            Id = review.Id,
            BookingId = review.BookingId,
            CustomerId = review.CustomerId,
            ProviderId = review.ProviderId,
            Rating = review.Rating,
            Comment = review.Comment,
            Status = review.Status,
            CreatedUtc = EnsureUtc(review.CreatedUtc),
            PublishedUtc = review.PublishedUtc
        };

    private static DateTime EnsureUtc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}

public sealed class MongoRatingSummaryRepository(IMongoDatabase database, IOptions<MongoOptions> mongoOptions) : IRatingSummaryRepository
{
    private IMongoCollection<RatingSummaryDocument> Collection => database.GetCollection<RatingSummaryDocument>(MarketplaceMongoSchema.RatingSummaries(mongoOptions.Value.CollectionPrefix));

    public async Task<RatingSummary?> GetByProviderIdAsync(string providerId, CancellationToken cancellationToken)
        => MapOrDefault(await Collection.Find(document => document.ProviderId == providerId).FirstOrDefaultAsync(cancellationToken));

    public Task SaveAsync(RatingSummary summary, CancellationToken cancellationToken)
        => Collection.ReplaceOneAsync(document => document.ProviderId == summary.ProviderId, Map(summary), new ReplaceOptions { IsUpsert = true }, cancellationToken);

    private static RatingSummary? MapOrDefault(RatingSummaryDocument? document)
    {
        if (document is null)
        {
            return null;
        }

        var summary = RatingSummary.Empty(document.ProviderId, EnsureUtc(document.UpdatedUtc));
        foreach (var pair in document.RatingCounts.OrderBy(pair => pair.Key))
        {
            for (var index = 0; index < pair.Value; index++)
            {
                summary.ApplyPublishedReview(pair.Key, EnsureUtc(document.UpdatedUtc));
            }
        }

        return summary;
    }

    private static RatingSummaryDocument Map(RatingSummary summary)
        => new()
        {
            ProviderId = summary.ProviderId,
            AverageRating = summary.AverageRating,
            TotalReviews = summary.TotalReviews,
            RatingCounts = summary.RatingCounts.ToDictionary(),
            UpdatedUtc = EnsureUtc(summary.UpdatedUtc)
        };

    private static DateTime EnsureUtc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}
