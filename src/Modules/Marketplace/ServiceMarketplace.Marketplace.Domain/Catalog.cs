using ServiceMarketplace.SharedKernel.Primitives;
using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.Marketplace.Domain;

public sealed class ServiceCategory
{
    private ServiceCategory(string id, string slug, string displayName, string? parentCategoryId, bool isActive, int displayOrder, DateTime createdUtc, DateTime updatedUtc)
    {
        Id = id;
        Slug = slug;
        DisplayName = displayName;
        ParentCategoryId = parentCategoryId;
        IsActive = isActive;
        DisplayOrder = displayOrder;
        CreatedUtc = createdUtc;
        UpdatedUtc = updatedUtc;
    }

    public string Id { get; }
    public string Slug { get; private set; }
    public string DisplayName { get; private set; }
    public string? ParentCategoryId { get; }
    public bool IsActive { get; private set; }
    public int DisplayOrder { get; private set; }
    public DateTime CreatedUtc { get; }
    public DateTime UpdatedUtc { get; private set; }

    public static Result<ServiceCategory> Create(string id, string slug, string displayName, string? parentCategoryId, int displayOrder, DateTime createdUtc)
    {
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(slug) || string.IsNullOrWhiteSpace(displayName))
        {
            return Result<ServiceCategory>.Failure(new Error("marketplace.service_category.required", "Category id, slug, and display name are required."));
        }

        if (createdUtc.Kind != DateTimeKind.Utc)
        {
            return Result<ServiceCategory>.Failure(new Error("marketplace.service_category.created_utc_required", "Category timestamps must use UTC."));
        }

        return Result<ServiceCategory>.Success(new ServiceCategory(id.Trim(), slug.Trim().ToLowerInvariant(), displayName.Trim(), string.IsNullOrWhiteSpace(parentCategoryId) ? null : parentCategoryId.Trim(), true, displayOrder, createdUtc, createdUtc));
    }

    public Result Rename(string displayName, string slug, DateTime updatedUtc)
    {
        if (string.IsNullOrWhiteSpace(displayName) || string.IsNullOrWhiteSpace(slug))
        {
            return Result.Failure(new Error("marketplace.service_category.required", "Category display name and slug are required."));
        }

        if (updatedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("marketplace.service_category.updated_utc_required", "Category updates must use UTC."));
        }

        DisplayName = displayName.Trim();
        Slug = slug.Trim().ToLowerInvariant();
        UpdatedUtc = updatedUtc;
        return Result.Success();
    }

    public Result SetActive(bool active, DateTime updatedUtc)
    {
        if (updatedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("marketplace.service_category.updated_utc_required", "Category updates must use UTC."));
        }

        IsActive = active;
        UpdatedUtc = updatedUtc;
        return Result.Success();
    }
}

public sealed class ServiceOffering
{
    private readonly List<string> coverageZoneCodes = [];
    private readonly List<string> searchTags = [];

    private ServiceOffering(string id, string providerId, string categoryId, string title, string summary, PricingModel pricingModel, Money basePrice, OfferingStatus status, int minimumLeadTimeHours, IEnumerable<string> coverageZoneCodes, IEnumerable<string> searchTags, DateTime createdUtc, DateTime updatedUtc, DateTime? publishedUtc)
    {
        Id = id;
        ProviderId = providerId;
        CategoryId = categoryId;
        Title = title;
        Summary = summary;
        PricingModel = pricingModel;
        BasePrice = basePrice;
        Status = status;
        MinimumLeadTimeHours = minimumLeadTimeHours;
        this.coverageZoneCodes.AddRange(coverageZoneCodes);
        this.searchTags.AddRange(searchTags);
        CreatedUtc = createdUtc;
        UpdatedUtc = updatedUtc;
        PublishedUtc = publishedUtc;
    }

    public string Id { get; }
    public string ProviderId { get; }
    public string CategoryId { get; }
    public string Title { get; private set; }
    public string Summary { get; private set; }
    public PricingModel PricingModel { get; private set; }
    public Money BasePrice { get; private set; }
    public OfferingStatus Status { get; private set; }
    public int MinimumLeadTimeHours { get; private set; }
    public IReadOnlyCollection<string> CoverageZoneCodes => coverageZoneCodes;
    public IReadOnlyCollection<string> SearchTags => searchTags;
    public DateTime CreatedUtc { get; }
    public DateTime UpdatedUtc { get; private set; }
    public DateTime? PublishedUtc { get; private set; }

    public static Result<ServiceOffering> Create(string id, string providerId, string categoryId, string title, string summary, PricingModel pricingModel, Money basePrice, int minimumLeadTimeHours, IEnumerable<string> coverageZoneCodes, IEnumerable<string> searchTags, DateTime createdUtc)
    {
        if (new[] { id, providerId, categoryId, title, summary }.Any(string.IsNullOrWhiteSpace))
        {
            return Result<ServiceOffering>.Failure(new Error("marketplace.service_offering.required", "Service offering metadata is incomplete."));
        }

        if (minimumLeadTimeHours < 0)
        {
            return Result<ServiceOffering>.Failure(new Error("marketplace.service_offering.lead_time_invalid", "Minimum lead time cannot be negative."));
        }

        if (createdUtc.Kind != DateTimeKind.Utc)
        {
            return Result<ServiceOffering>.Failure(new Error("marketplace.service_offering.created_utc_required", "Service offering timestamps must use UTC."));
        }

        var distinctCoverageZones = coverageZoneCodes.Where(value => !string.IsNullOrWhiteSpace(value)).Select(value => value.Trim().ToUpperInvariant()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (distinctCoverageZones.Length == 0)
        {
            return Result<ServiceOffering>.Failure(new Error("marketplace.service_offering.coverage_required", "At least one coverage zone is required."));
        }

        return Result<ServiceOffering>.Success(new ServiceOffering(id.Trim(), providerId.Trim(), categoryId.Trim(), title.Trim(), summary.Trim(), pricingModel, basePrice, OfferingStatus.Draft, minimumLeadTimeHours, distinctCoverageZones, searchTags.Where(value => !string.IsNullOrWhiteSpace(value)).Select(value => value.Trim().ToLowerInvariant()).Distinct(StringComparer.OrdinalIgnoreCase), createdUtc, createdUtc, null));
    }

    public Result Publish(DateTime publishedUtc)
    {
        if (publishedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("marketplace.service_offering.publish_utc_required", "Offering publication must use UTC."));
        }

        Status = OfferingStatus.Published;
        PublishedUtc = publishedUtc;
        UpdatedUtc = publishedUtc;
        return Result.Success();
    }

    public Result Archive(DateTime archivedUtc)
    {
        if (archivedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("marketplace.service_offering.archive_utc_required", "Offering archive operations must use UTC."));
        }

        Status = OfferingStatus.Archived;
        UpdatedUtc = archivedUtc;
        return Result.Success();
    }
}

public enum PricingModel
{
    Fixed = 1,
    Hourly = 2,
    QuoteBased = 3,
    Subscription = 4
}

public enum OfferingStatus
{
    Draft = 1,
    Published = 2,
    Suspended = 3,
    Archived = 4
}

