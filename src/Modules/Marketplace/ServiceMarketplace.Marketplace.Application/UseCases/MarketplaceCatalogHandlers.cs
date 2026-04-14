using Microsoft.Extensions.Logging;
using ServiceMarketplace.Contracts.Marketplace;
using ServiceMarketplace.Marketplace.Application.Abstractions;
using ServiceMarketplace.Marketplace.Domain;
using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.Marketplace.Application.UseCases;

public sealed record CreateServiceCategoryCommand(UpsertServiceCategoryRequest Request);
public sealed record UpdateServiceCategoryCommand(string CategoryId, UpsertServiceCategoryRequest Request);
public sealed record SetServiceCategoryActivationCommand(string CategoryId, bool IsActive);
public sealed record ListCurrentProviderOfferingsQuery(string ProviderId);
public sealed record CreateServiceOfferingCommand(ProviderDiscoveryProjection Provider, UpsertServiceOfferingRequest Request);
public sealed record UpdateServiceOfferingCommand(string OfferingId, ProviderDiscoveryProjection Provider, UpsertServiceOfferingRequest Request);
public sealed record ChangeServiceOfferingStatusCommand(string OfferingId, ProviderDiscoveryProjection Provider, string Status);
public sealed record SearchServiceOfferingsQuery(SearchServiceOfferingsRequest Request, IReadOnlyCollection<string>? FilteredProviderIds = null);
public sealed record ListSearchCandidateProviderIdsQuery(SearchServiceOfferingsRequest Request);
public sealed record GetMarketplaceProviderPublicProfileQuery(string PublicSlug);

public sealed class ListPublicServiceCategoriesHandler(IServiceCategoryRepository categoryRepository)
{
    public async Task<Result<IReadOnlyList<ServiceCategoryResponse>>> HandleAsync(CancellationToken cancellationToken)
        => Result<IReadOnlyList<ServiceCategoryResponse>>.Success(
            (await categoryRepository.ListActiveAsync(cancellationToken))
            .OrderBy(category => category.SortOrder)
            .ThenBy(category => category.Name, StringComparer.OrdinalIgnoreCase)
            .Select(MarketplaceCatalogHandlerSupport.MapCategory)
            .ToArray());
}

public sealed class ListAdminServiceCategoriesHandler(IServiceCategoryRepository categoryRepository)
{
    public async Task<Result<IReadOnlyList<ServiceCategoryResponse>>> HandleAsync(CancellationToken cancellationToken)
        => Result<IReadOnlyList<ServiceCategoryResponse>>.Success(
            (await categoryRepository.ListAllAsync(cancellationToken))
            .OrderBy(category => category.SortOrder)
            .ThenBy(category => category.Name, StringComparer.OrdinalIgnoreCase)
            .Select(MarketplaceCatalogHandlerSupport.MapCategory)
            .ToArray());
}

public sealed class CreateServiceCategoryHandler(
    IServiceCategoryRepository categoryRepository,
    TimeProvider timeProvider,
    ILogger<CreateServiceCategoryHandler> logger)
{
    public async Task<Result<ServiceCategoryResponse>> HandleAsync(CreateServiceCategoryCommand command, CancellationToken cancellationToken)
    {
        var slugConflict = await categoryRepository.GetBySlugAsync(command.Request.Slug, cancellationToken);
        if (slugConflict is not null)
        {
            return Result<ServiceCategoryResponse>.Failure(new Error("marketplace.service_category.slug_conflict", "A service category with the same slug already exists."));
        }

        var categories = await categoryRepository.ListAllAsync(cancellationToken);
        var hierarchyValidation = MarketplaceCatalogHandlerSupport.ValidateHierarchy(command.Request.ParentCategoryId, null, categories);
        if (hierarchyValidation.IsFailure)
        {
            return Result<ServiceCategoryResponse>.Failure(hierarchyValidation.Error!);
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var categoryResult = ServiceCategory.Create(
            Guid.NewGuid().ToString("N"),
            command.Request.Name,
            command.Request.Slug,
            command.Request.ParentCategoryId,
            command.Request.Vertical,
            command.Request.Tags,
            command.Request.SortOrder,
            utcNow);

        if (categoryResult.IsFailure)
        {
            return Result<ServiceCategoryResponse>.Failure(categoryResult.Error!);
        }

        await categoryRepository.SaveAsync(categoryResult.Value!, cancellationToken);
        logger.LogInformation("Created service category {CategoryId} with slug {CategorySlug}.", categoryResult.Value!.Id, categoryResult.Value.Slug);
        return Result<ServiceCategoryResponse>.Success(MarketplaceCatalogHandlerSupport.MapCategory(categoryResult.Value!));
    }
}

public sealed class UpdateServiceCategoryHandler(
    IServiceCategoryRepository categoryRepository,
    IServiceOfferingRepository offeringRepository,
    IServiceOfferingSearchRepository searchRepository,
    TimeProvider timeProvider,
    ILogger<UpdateServiceCategoryHandler> logger)
{
    public async Task<Result<ServiceCategoryResponse>> HandleAsync(UpdateServiceCategoryCommand command, CancellationToken cancellationToken)
    {
        var category = await categoryRepository.GetByIdAsync(command.CategoryId, cancellationToken);
        if (category is null)
        {
            return Result<ServiceCategoryResponse>.Failure(new Error("marketplace.service_category.missing", "The requested service category could not be found."));
        }

        var slugConflict = await categoryRepository.GetBySlugAsync(command.Request.Slug, cancellationToken);
        if (slugConflict is not null && !string.Equals(slugConflict.Id, category.Id, StringComparison.OrdinalIgnoreCase))
        {
            return Result<ServiceCategoryResponse>.Failure(new Error("marketplace.service_category.slug_conflict", "A service category with the same slug already exists."));
        }

        var categories = await categoryRepository.ListAllAsync(cancellationToken);
        var hierarchyValidation = MarketplaceCatalogHandlerSupport.ValidateHierarchy(command.Request.ParentCategoryId, category.Id, categories);
        if (hierarchyValidation.IsFailure)
        {
            return Result<ServiceCategoryResponse>.Failure(hierarchyValidation.Error!);
        }

        var updateResult = category.UpdateDetails(
            command.Request.Name,
            command.Request.Slug,
            command.Request.ParentCategoryId,
            command.Request.Vertical,
            command.Request.Tags,
            command.Request.SortOrder,
            timeProvider.GetUtcNow().UtcDateTime);

        if (updateResult.IsFailure)
        {
            return Result<ServiceCategoryResponse>.Failure(updateResult.Error!);
        }

        await categoryRepository.SaveAsync(category, cancellationToken);
        await MarketplaceCatalogHandlerSupport.RebuildCategorySearchDocumentsAsync(category, offeringRepository, searchRepository, cancellationToken);
        logger.LogInformation("Updated service category {CategoryId}.", category.Id);
        return Result<ServiceCategoryResponse>.Success(MarketplaceCatalogHandlerSupport.MapCategory(category));
    }
}

public sealed class SetServiceCategoryActivationHandler(
    IServiceCategoryRepository categoryRepository,
    IServiceOfferingRepository offeringRepository,
    IServiceOfferingSearchRepository searchRepository,
    TimeProvider timeProvider,
    ILogger<SetServiceCategoryActivationHandler> logger)
{
    public async Task<Result<ServiceCategoryResponse>> HandleAsync(SetServiceCategoryActivationCommand command, CancellationToken cancellationToken)
    {
        var category = await categoryRepository.GetByIdAsync(command.CategoryId, cancellationToken);
        if (category is null)
        {
            return Result<ServiceCategoryResponse>.Failure(new Error("marketplace.service_category.missing", "The requested service category could not be found."));
        }

        var activationResult = category.SetActive(command.IsActive, timeProvider.GetUtcNow().UtcDateTime);
        if (activationResult.IsFailure)
        {
            return Result<ServiceCategoryResponse>.Failure(activationResult.Error!);
        }

        await categoryRepository.SaveAsync(category, cancellationToken);
        await MarketplaceCatalogHandlerSupport.RebuildCategorySearchDocumentsAsync(category, offeringRepository, searchRepository, cancellationToken);
        logger.LogInformation("Set service category {CategoryId} active={IsActive}.", category.Id, command.IsActive);
        return Result<ServiceCategoryResponse>.Success(MarketplaceCatalogHandlerSupport.MapCategory(category));
    }
}

public sealed class ListCurrentProviderOfferingsHandler(
    IServiceOfferingRepository offeringRepository,
    IServiceCategoryRepository categoryRepository)
{
    public async Task<Result<IReadOnlyList<ProviderOfferingSummaryResponse>>> HandleAsync(ListCurrentProviderOfferingsQuery query, CancellationToken cancellationToken)
    {
        var offerings = await offeringRepository.ListByProviderAsync(query.ProviderId, cancellationToken);
        var categories = (await categoryRepository.ListAllAsync(cancellationToken)).ToDictionary(category => category.Id, StringComparer.OrdinalIgnoreCase);

        return Result<IReadOnlyList<ProviderOfferingSummaryResponse>>.Success(
            offerings
                .OrderByDescending(offering => offering.UpdatedUtc)
                .Select(offering => MarketplaceCatalogHandlerSupport.MapOffering(offering, categories.GetValueOrDefault(offering.CategoryId)))
                .ToArray());
    }
}

public sealed class CreateServiceOfferingHandler(
    IServiceOfferingRepository offeringRepository,
    IServiceCategoryRepository categoryRepository,
    IServiceOfferingSearchRepository searchRepository,
    TimeProvider timeProvider,
    ILogger<CreateServiceOfferingHandler> logger)
{
    public async Task<Result<ProviderOfferingSummaryResponse>> HandleAsync(CreateServiceOfferingCommand command, CancellationToken cancellationToken)
    {
        var category = await categoryRepository.GetByIdAsync(command.Request.CategoryId, cancellationToken);
        if (category is null)
        {
            return Result<ProviderOfferingSummaryResponse>.Failure(new Error("marketplace.service_offering.category_missing", "The requested service category does not exist."));
        }

        var providerValidation = MarketplaceCatalogHandlerSupport.ValidateProviderProjection(command.Provider, category, requireVisible: false);
        if (providerValidation.IsFailure)
        {
            return Result<ProviderOfferingSummaryResponse>.Failure(providerValidation.Error!);
        }

        var pricingModel = MarketplaceCatalogHandlerSupport.TryParsePricingModel(command.Request.PricingModel);
        if (pricingModel.IsFailure)
        {
            return Result<ProviderOfferingSummaryResponse>.Failure(pricingModel.Error!);
        }

        var zoneApplicabilityMode = MarketplaceCatalogHandlerSupport.TryParseZoneApplicabilityMode(command.Request.ZoneApplicabilityMode);
        if (zoneApplicabilityMode.IsFailure)
        {
            return Result<ProviderOfferingSummaryResponse>.Failure(zoneApplicabilityMode.Error!);
        }

        var availabilityApplicabilityMode = MarketplaceCatalogHandlerSupport.TryParseAvailabilityApplicabilityMode(command.Request.AvailabilityApplicabilityMode);
        if (availabilityApplicabilityMode.IsFailure)
        {
            return Result<ProviderOfferingSummaryResponse>.Failure(availabilityApplicabilityMode.Error!);
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var offeringResult = ServiceOffering.Create(
            Guid.NewGuid().ToString("N"),
            command.Provider.ProviderProfileId,
            category.Id,
            command.Request.Title,
            command.Request.Description,
            pricingModel.Value!,
            command.Request.BasePrice,
            command.Request.MinPrice,
            command.Request.MaxPrice,
            command.Request.Currency,
            command.Request.EstimatedDurationMinutes,
            zoneApplicabilityMode.Value!,
            availabilityApplicabilityMode.Value!,
            command.Request.InstantBookEligible,
            command.Request.QuoteRequired,
            command.Request.SearchTags,
            utcNow);

        if (offeringResult.IsFailure)
        {
            return Result<ProviderOfferingSummaryResponse>.Failure(offeringResult.Error!);
        }

        await offeringRepository.SaveAsync(offeringResult.Value!, cancellationToken);
        await searchRepository.ReplaceAsync(MarketplaceCatalogHandlerSupport.BuildSearchDocument(offeringResult.Value!, category, command.Provider), cancellationToken);
        logger.LogInformation("Created provider offering {OfferingId} for provider {ProviderId}.", offeringResult.Value!.Id, command.Provider.ProviderProfileId);
        return Result<ProviderOfferingSummaryResponse>.Success(MarketplaceCatalogHandlerSupport.MapOffering(offeringResult.Value!, category));
    }
}

public sealed class UpdateServiceOfferingHandler(
    IServiceOfferingRepository offeringRepository,
    IServiceCategoryRepository categoryRepository,
    IServiceOfferingSearchRepository searchRepository,
    TimeProvider timeProvider,
    ILogger<UpdateServiceOfferingHandler> logger)
{
    public async Task<Result<ProviderOfferingSummaryResponse>> HandleAsync(UpdateServiceOfferingCommand command, CancellationToken cancellationToken)
    {
        var offering = await offeringRepository.GetByIdAsync(command.OfferingId, cancellationToken);
        if (offering is null)
        {
            return Result<ProviderOfferingSummaryResponse>.Failure(new Error("marketplace.service_offering.missing", "The requested service offering could not be found."));
        }

        if (!string.Equals(offering.ProviderId, command.Provider.ProviderProfileId, StringComparison.OrdinalIgnoreCase))
        {
            return Result<ProviderOfferingSummaryResponse>.Failure(new Error("marketplace.service_offering.forbidden", "This provider cannot modify the requested offering."));
        }

        var category = await categoryRepository.GetByIdAsync(command.Request.CategoryId, cancellationToken);
        if (category is null)
        {
            return Result<ProviderOfferingSummaryResponse>.Failure(new Error("marketplace.service_offering.category_missing", "The requested service category does not exist."));
        }

        var providerValidation = MarketplaceCatalogHandlerSupport.ValidateProviderProjection(command.Provider, category, requireVisible: false);
        if (providerValidation.IsFailure)
        {
            return Result<ProviderOfferingSummaryResponse>.Failure(providerValidation.Error!);
        }

        var pricingModel = MarketplaceCatalogHandlerSupport.TryParsePricingModel(command.Request.PricingModel);
        if (pricingModel.IsFailure)
        {
            return Result<ProviderOfferingSummaryResponse>.Failure(pricingModel.Error!);
        }

        var zoneApplicabilityMode = MarketplaceCatalogHandlerSupport.TryParseZoneApplicabilityMode(command.Request.ZoneApplicabilityMode);
        if (zoneApplicabilityMode.IsFailure)
        {
            return Result<ProviderOfferingSummaryResponse>.Failure(zoneApplicabilityMode.Error!);
        }

        var availabilityApplicabilityMode = MarketplaceCatalogHandlerSupport.TryParseAvailabilityApplicabilityMode(command.Request.AvailabilityApplicabilityMode);
        if (availabilityApplicabilityMode.IsFailure)
        {
            return Result<ProviderOfferingSummaryResponse>.Failure(availabilityApplicabilityMode.Error!);
        }

        var updateResult = offering.UpdateDetails(
            category.Id,
            command.Request.Title,
            command.Request.Description,
            pricingModel.Value!,
            command.Request.BasePrice,
            command.Request.MinPrice,
            command.Request.MaxPrice,
            command.Request.Currency,
            command.Request.EstimatedDurationMinutes,
            zoneApplicabilityMode.Value!,
            availabilityApplicabilityMode.Value!,
            command.Request.InstantBookEligible,
            command.Request.QuoteRequired,
            command.Request.SearchTags,
            timeProvider.GetUtcNow().UtcDateTime);

        if (updateResult.IsFailure)
        {
            return Result<ProviderOfferingSummaryResponse>.Failure(updateResult.Error!);
        }

        await offeringRepository.SaveAsync(offering, cancellationToken);
        await searchRepository.ReplaceAsync(MarketplaceCatalogHandlerSupport.BuildSearchDocument(offering, category, command.Provider), cancellationToken);
        logger.LogInformation("Updated provider offering {OfferingId}.", offering.Id);
        return Result<ProviderOfferingSummaryResponse>.Success(MarketplaceCatalogHandlerSupport.MapOffering(offering, category));
    }
}

public sealed class ChangeServiceOfferingStatusHandler(
    IServiceOfferingRepository offeringRepository,
    IServiceCategoryRepository categoryRepository,
    IServiceOfferingSearchRepository searchRepository,
    TimeProvider timeProvider,
    ILogger<ChangeServiceOfferingStatusHandler> logger)
{
    public async Task<Result<ProviderOfferingSummaryResponse>> HandleAsync(ChangeServiceOfferingStatusCommand command, CancellationToken cancellationToken)
    {
        var offering = await offeringRepository.GetByIdAsync(command.OfferingId, cancellationToken);
        if (offering is null)
        {
            return Result<ProviderOfferingSummaryResponse>.Failure(new Error("marketplace.service_offering.missing", "The requested service offering could not be found."));
        }

        if (!string.Equals(offering.ProviderId, command.Provider.ProviderProfileId, StringComparison.OrdinalIgnoreCase))
        {
            return Result<ProviderOfferingSummaryResponse>.Failure(new Error("marketplace.service_offering.forbidden", "This provider cannot modify the requested offering."));
        }

        var category = await categoryRepository.GetByIdAsync(offering.CategoryId, cancellationToken);
        if (category is null)
        {
            return Result<ProviderOfferingSummaryResponse>.Failure(new Error("marketplace.service_offering.category_missing", "The service category for this offering could not be found."));
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        Result transitionResult = command.Status.Trim().ToLowerInvariant() switch
        {
            "active" => ActivateOffering(offering, command.Provider, category, utcNow),
            "inactive" => offering.Deactivate(utcNow),
            "archived" => offering.Archive(utcNow),
            _ => Result.Failure(new Error("marketplace.service_offering.status_invalid", "The requested service offering status is not supported."))
        };

        if (transitionResult.IsFailure)
        {
            return Result<ProviderOfferingSummaryResponse>.Failure(transitionResult.Error!);
        }

        await offeringRepository.SaveAsync(offering, cancellationToken);
        await searchRepository.ReplaceAsync(MarketplaceCatalogHandlerSupport.BuildSearchDocument(offering, category, command.Provider), cancellationToken);
        logger.LogInformation("Changed provider offering {OfferingId} status to {Status}.", offering.Id, offering.Status);
        return Result<ProviderOfferingSummaryResponse>.Success(MarketplaceCatalogHandlerSupport.MapOffering(offering, category));
    }

    private static Result ActivateOffering(ServiceOffering offering, ProviderDiscoveryProjection provider, ServiceCategory category, DateTime utcNow)
    {
        var providerValidation = MarketplaceCatalogHandlerSupport.ValidateProviderProjection(provider, category, requireVisible: true);
        if (providerValidation.IsFailure)
        {
            return providerValidation;
        }

        if (!category.IsActive)
        {
            return Result.Failure(new Error("marketplace.service_offering.category_inactive", "Offerings cannot be activated against inactive categories."));
        }

        return offering.Activate(utcNow);
    }
}

public sealed class SearchServiceOfferingsHandler(
    IServiceOfferingSearchRepository searchRepository,
    ILogger<SearchServiceOfferingsHandler> logger)
{
    public async Task<Result<SearchServiceOfferingsResponse>> HandleAsync(SearchServiceOfferingsQuery query, CancellationToken cancellationToken)
    {
        var take = query.Request.Take <= 0 ? 12 : Math.Min(query.Request.Take, 50);
        var skip = Math.Max(0, query.Request.Skip);
        var sortBy = MarketplaceCatalogHandlerSupport.NormalizeSortBy(query.Request.SortBy);

        var result = await searchRepository.SearchAsync(
            new ServiceOfferingSearchCriteria(
                MarketplaceCatalogHandlerSupport.NormalizeOptional(query.Request.Query),
                MarketplaceCatalogHandlerSupport.NormalizeOptional(query.Request.CategorySlug),
                MarketplaceCatalogHandlerSupport.NormalizeOptional(query.Request.CoverageZoneCode),
                query.Request.MinimumPrice,
                query.Request.MaximumPrice,
                query.Request.AvailabilityDayOfWeek,
                null,
                query.Request.VerifiedOnly,
                query.Request.InstantBookOnly,
                sortBy,
                skip,
                take),
            query.FilteredProviderIds,
            cancellationToken);

        logger.LogInformation(
            "Marketplace discovery search executed. Query={Query}, Category={CategorySlug}, Zone={CoverageZoneCode}, Results={ResultCount}.",
            query.Request.Query,
            query.Request.CategorySlug,
            query.Request.CoverageZoneCode,
            result.Items.Count);

        return Result<SearchServiceOfferingsResponse>.Success(new SearchServiceOfferingsResponse(
            result.Items.Select(MarketplaceCatalogHandlerSupport.MapSearchItem).ToArray(),
            (int)Math.Min(result.TotalCount, int.MaxValue),
            MarketplaceCatalogHandlerSupport.NormalizeOptional(query.Request.Query),
            MarketplaceCatalogHandlerSupport.NormalizeOptional(query.Request.CategorySlug),
            MarketplaceCatalogHandlerSupport.NormalizeOptional(query.Request.CoverageZoneCode),
            query.Request.MinimumPrice,
            query.Request.MaximumPrice,
            query.Request.AvailabilityDayOfWeek,
            query.Request.MinimumRating,
            query.Request.VerifiedOnly,
            query.Request.InstantBookOnly,
            sortBy));
    }
}

public sealed class ListSearchCandidateProviderIdsHandler(IServiceOfferingSearchRepository searchRepository)
{
    public async Task<Result<IReadOnlyList<string>>> HandleAsync(ListSearchCandidateProviderIdsQuery query, CancellationToken cancellationToken)
    {
        var criteria = new ServiceOfferingSearchCriteria(
            MarketplaceCatalogHandlerSupport.NormalizeOptional(query.Request.Query),
            MarketplaceCatalogHandlerSupport.NormalizeOptional(query.Request.CategorySlug),
            MarketplaceCatalogHandlerSupport.NormalizeOptional(query.Request.CoverageZoneCode),
            query.Request.MinimumPrice,
            query.Request.MaximumPrice,
            query.Request.AvailabilityDayOfWeek,
            null,
            query.Request.VerifiedOnly,
            query.Request.InstantBookOnly,
            MarketplaceCatalogHandlerSupport.NormalizeSortBy(query.Request.SortBy),
            0,
            Math.Max(1, query.Request.Take));

        return Result<IReadOnlyList<string>>.Success(await searchRepository.ListMatchingProviderIdsAsync(criteria, cancellationToken));
    }
}

public sealed class GetMarketplaceProviderPublicProfileHandler(IServiceOfferingSearchRepository searchRepository)
{
    public async Task<Result<MarketplaceProviderPublicProfileResponse>> HandleAsync(GetMarketplaceProviderPublicProfileQuery query, CancellationToken cancellationToken)
    {
        var providerSlug = MarketplaceCatalogHandlerSupport.NormalizeOptional(query.PublicSlug);
        if (string.IsNullOrWhiteSpace(providerSlug))
        {
            return Result<MarketplaceProviderPublicProfileResponse>.Failure(new Error("marketplace.provider_public_profile.slug_required", "A provider public slug is required."));
        }

        var documents = await searchRepository.ListByProviderPublicSlugAsync(providerSlug, cancellationToken);
        if (documents.Count == 0)
        {
            return Result<MarketplaceProviderPublicProfileResponse>.Failure(new Error("marketplace.provider_public_profile.missing", "The marketplace provider profile could not be found."));
        }

        var primary = documents[0];
        var offerings = documents
            .OrderBy(document => document.Title, StringComparer.OrdinalIgnoreCase)
            .Select(document => new ProviderOfferingSummaryResponse(
                document.OfferingId,
                document.ProviderId,
                document.CategoryId,
                document.CategoryName,
                document.CategorySlug,
                document.Title,
                document.Description,
                document.PricingModel,
                document.BasePrice,
                document.MinPrice,
                document.MaxPrice,
                document.Currency,
                document.EstimatedDurationMinutes,
                ZoneApplicabilityMode.ProviderCoverage.ToString(),
                AvailabilityApplicabilityMode.ProviderAvailability.ToString(),
                document.InstantBookEligible,
                document.QuoteRequired,
                ServiceOfferingStatus.Active.ToString(),
                Array.Empty<string>(),
                document.PublishedUtc ?? document.UpdatedUtc,
                document.UpdatedUtc,
                document.PublishedUtc))
            .ToArray();

        return Result<MarketplaceProviderPublicProfileResponse>.Success(new MarketplaceProviderPublicProfileResponse(
            primary.ProviderId,
            primary.ProviderPublicSlug,
            primary.ProviderDisplayName,
            primary.ProviderBusinessName,
            primary.CustomerVisibleTrustSummary,
            primary.TrustBadges,
            primary.IsVerified,
            documents.SelectMany(document => document.CoverageZoneCodes).Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
            documents.SelectMany(document => document.CoverageZoneDisplayNames).Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
            offerings,
            null,
            0,
            primary.AverageResponseMinutes,
            primary.ResponseRatePercent,
            []));
    }
}

internal static class MarketplaceCatalogHandlerSupport
{
    internal static ServiceCategoryResponse MapCategory(ServiceCategory category)
        => new(
            category.Id,
            category.Name,
            category.Slug,
            category.ParentCategoryId,
            category.IsActive,
            category.Vertical,
            category.Tags.ToArray(),
            category.SortOrder,
            category.CreatedUtc,
            category.UpdatedUtc);

    internal static ProviderOfferingSummaryResponse MapOffering(ServiceOffering offering, ServiceCategory? category)
        => new(
            offering.Id,
            offering.ProviderId,
            offering.CategoryId,
            category?.Name ?? "Unknown category",
            category?.Slug ?? string.Empty,
            offering.Title,
            offering.Description,
            offering.PricingModel.ToString(),
            offering.BasePrice,
            offering.MinPrice,
            offering.MaxPrice,
            offering.Currency,
            offering.EstimatedDurationMinutes,
            offering.ZoneApplicabilityMode.ToString(),
            offering.AvailabilityApplicabilityMode.ToString(),
            offering.InstantBookEligible,
            offering.QuoteRequired,
            offering.Status.ToString(),
            offering.SearchTags.ToArray(),
            offering.CreatedUtc,
            offering.UpdatedUtc,
            offering.PublishedUtc);

    internal static ServiceOfferingSearchItemResponse MapSearchItem(ServiceOfferingSearchDocument document)
        => new(
            document.OfferingId,
            document.ProviderId,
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
            document.Currency,
            document.EstimatedDurationMinutes,
            document.CoverageZoneCodes,
            document.CoverageZoneDisplayNames,
            document.TrustBadges,
            document.IsVerified,
            document.InstantBookEligible,
            document.QuoteRequired,
            null,
            0,
            document.AverageResponseMinutes,
            document.ResponseRatePercent);

    internal static ServiceOfferingSearchDocument BuildSearchDocument(ServiceOffering offering, ServiceCategory category, ProviderDiscoveryProjection provider)
    {
        var searchable = offering.IsSearchable && category.IsActive && provider.IsPubliclyVisible;
        var priceFloor = ComputePriceFloor(offering);
        var priceCeiling = ComputePriceCeiling(offering);

        return new ServiceOfferingSearchDocument(
            offering.Id,
            offering.ProviderId,
            provider.UserId,
            provider.ProviderProfileId,
            provider.PublicSlug,
            provider.PublicDisplayName,
            provider.BusinessName,
            category.Id,
            category.Slug,
            category.Name,
            offering.Title,
            offering.Description,
            offering.PricingModel.ToString(),
            offering.BasePrice,
            offering.MinPrice,
            offering.MaxPrice,
            priceFloor,
            priceCeiling,
            offering.Currency,
            offering.EstimatedDurationMinutes,
            provider.CoverageZones.Select(zone => zone.ZoneCode).Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
            provider.CoverageZones.Select(zone => zone.DisplayName).Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
            provider.AvailableDayOfWeeks.Distinct().OrderBy(day => day).ToArray(),
            offering.SearchTags.ToArray(),
            offering.InstantBookEligible,
            offering.QuoteRequired,
            provider.IsVerified,
            provider.TrustBadges.ToArray(),
            provider.CustomerVisibleTrustSummary,
            null,
            null,
            searchable,
            offering.UpdatedUtc,
            offering.PublishedUtc);
    }

    internal static async Task RebuildCategorySearchDocumentsAsync(
        ServiceCategory category,
        IServiceOfferingRepository offeringRepository,
        IServiceOfferingSearchRepository searchRepository,
        CancellationToken cancellationToken)
    {
        var offerings = await offeringRepository.ListByCategoryAsync(category.Id, cancellationToken);
        var updatedDocuments = new List<ServiceOfferingSearchDocument>(offerings.Count);

        foreach (var offering in offerings)
        {
            var existingDocument = await searchRepository.GetByOfferingIdAsync(offering.Id, cancellationToken);
            if (existingDocument is null)
            {
                continue;
            }

            updatedDocuments.Add(existingDocument with
            {
                CategorySlug = category.Slug,
                CategoryName = category.Name,
                Searchable = existingDocument.Searchable && category.IsActive,
                UpdatedUtc = category.UpdatedUtc
            });
        }

        if (updatedDocuments.Count > 0)
        {
            await searchRepository.ReplaceManyAsync(updatedDocuments, cancellationToken);
        }
    }

    internal static Result ValidateProviderProjection(ProviderDiscoveryProjection provider, ServiceCategory category, bool requireVisible)
    {
        if (string.IsNullOrWhiteSpace(provider.ProviderProfileId))
        {
            return Result.Failure(new Error("marketplace.provider_projection.missing", "The provider projection is incomplete."));
        }

        if (!provider.ServiceCategoryCodes.Contains(category.Slug, StringComparer.OrdinalIgnoreCase))
        {
            return Result.Failure(new Error("marketplace.service_offering.category_not_authorized", "The provider is not currently aligned to the selected service category."));
        }

        if (requireVisible && !provider.IsPubliclyVisible)
        {
            return Result.Failure(new Error("marketplace.service_offering.provider_not_discoverable", "Only publicly visible providers can activate discoverable offerings."));
        }

        return Result.Success();
    }

    internal static Result ValidateHierarchy(string? parentCategoryId, string? categoryId, IReadOnlyList<ServiceCategory> categories)
    {
        if (string.IsNullOrWhiteSpace(parentCategoryId))
        {
            return Result.Success();
        }

        if (!categories.Any(category => string.Equals(category.Id, parentCategoryId, StringComparison.OrdinalIgnoreCase)))
        {
            return Result.Failure(new Error("marketplace.service_category.parent_missing", "The selected parent service category could not be found."));
        }

        if (string.IsNullOrWhiteSpace(categoryId))
        {
            return Result.Success();
        }

        var lookup = categories.ToDictionary(category => category.Id, StringComparer.OrdinalIgnoreCase);
        var currentParentId = parentCategoryId;
        while (!string.IsNullOrWhiteSpace(currentParentId))
        {
            if (string.Equals(currentParentId, categoryId, StringComparison.OrdinalIgnoreCase))
            {
                return Result.Failure(new Error("marketplace.service_category.circular_hierarchy", "Circular service category hierarchies are not allowed."));
            }

            currentParentId = lookup.TryGetValue(currentParentId, out var parent) ? parent.ParentCategoryId : null;
        }

        return Result.Success();
    }

    internal static Result<ServiceOfferingPricingModel> TryParsePricingModel(string value)
        => Enum.TryParse<ServiceOfferingPricingModel>(NormalizeOptional(value), true, out var parsed)
            ? Result<ServiceOfferingPricingModel>.Success(parsed)
            : Result<ServiceOfferingPricingModel>.Failure(new Error("marketplace.service_offering.pricing_model_invalid", "The requested pricing model is not supported."));

    internal static Result<ZoneApplicabilityMode> TryParseZoneApplicabilityMode(string value)
        => Enum.TryParse<ZoneApplicabilityMode>(NormalizeOptional(value), true, out var parsed)
            ? Result<ZoneApplicabilityMode>.Success(parsed)
            : Result<ZoneApplicabilityMode>.Failure(new Error("marketplace.service_offering.zone_mode_invalid", "The requested zone applicability mode is not supported."));

    internal static Result<AvailabilityApplicabilityMode> TryParseAvailabilityApplicabilityMode(string value)
        => Enum.TryParse<AvailabilityApplicabilityMode>(NormalizeOptional(value), true, out var parsed)
            ? Result<AvailabilityApplicabilityMode>.Success(parsed)
            : Result<AvailabilityApplicabilityMode>.Failure(new Error("marketplace.service_offering.availability_mode_invalid", "The requested availability applicability mode is not supported."));

    internal static string NormalizeOptional(string? value)
        => string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();

    internal static string NormalizeSortBy(string? sortBy)
        => string.Equals(sortBy, "price_desc", StringComparison.OrdinalIgnoreCase)
            ? "price_desc"
            : string.Equals(sortBy, "newest", StringComparison.OrdinalIgnoreCase)
                ? "newest"
                : "price_asc";

    internal static decimal? ComputePriceFloor(ServiceOffering offering)
        => offering.PricingModel switch
        {
            ServiceOfferingPricingModel.Fixed or ServiceOfferingPricingModel.Hourly => offering.BasePrice,
            ServiceOfferingPricingModel.Range => offering.MinPrice,
            _ => null
        };

    internal static decimal? ComputePriceCeiling(ServiceOffering offering)
        => offering.PricingModel switch
        {
            ServiceOfferingPricingModel.Fixed or ServiceOfferingPricingModel.Hourly => offering.BasePrice,
            ServiceOfferingPricingModel.Range => offering.MaxPrice,
            _ => null
        };
}
