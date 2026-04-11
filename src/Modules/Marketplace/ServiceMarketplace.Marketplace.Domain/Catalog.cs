using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.Marketplace.Domain;

public sealed class ServiceCategory
{
    private readonly List<string> tags = [];

    private ServiceCategory(
        string id,
        string name,
        string slug,
        string? parentCategoryId,
        bool isActive,
        string? vertical,
        IEnumerable<string> tags,
        int sortOrder,
        DateTime createdUtc,
        DateTime updatedUtc)
    {
        Id = id;
        Name = name;
        Slug = slug;
        ParentCategoryId = parentCategoryId;
        IsActive = isActive;
        Vertical = vertical;
        this.tags.AddRange(tags);
        SortOrder = sortOrder;
        CreatedUtc = createdUtc;
        UpdatedUtc = updatedUtc;
    }

    public string Id { get; }
    public string Name { get; private set; }
    public string Slug { get; private set; }
    public string? ParentCategoryId { get; private set; }
    public bool IsActive { get; private set; }
    public string? Vertical { get; private set; }
    public IReadOnlyCollection<string> Tags => tags;
    public int SortOrder { get; private set; }
    public DateTime CreatedUtc { get; }
    public DateTime UpdatedUtc { get; private set; }

    public static Result<ServiceCategory> Create(
        string id,
        string name,
        string slug,
        string? parentCategoryId,
        string? vertical,
        IEnumerable<string> tags,
        int sortOrder,
        DateTime createdUtc)
    {
        var validation = Validate(id, name, slug, parentCategoryId, sortOrder, createdUtc, "created");
        if (validation.IsFailure)
        {
            return Result<ServiceCategory>.Failure(validation.Error!);
        }

        return Result<ServiceCategory>.Success(new ServiceCategory(
            id.Trim(),
            name.Trim(),
            NormalizeSlug(slug),
            NormalizeOptional(parentCategoryId),
            true,
            NormalizeOptional(vertical),
            NormalizeTags(tags),
            sortOrder,
            createdUtc,
            createdUtc));
    }

    public static Result<ServiceCategory> Rehydrate(
        string id,
        string name,
        string slug,
        string? parentCategoryId,
        bool isActive,
        string? vertical,
        IEnumerable<string> tags,
        int sortOrder,
        DateTime createdUtc,
        DateTime updatedUtc)
    {
        var validation = Validate(id, name, slug, parentCategoryId, sortOrder, createdUtc, "created");
        if (validation.IsFailure)
        {
            return Result<ServiceCategory>.Failure(validation.Error!);
        }

        if (updatedUtc.Kind != DateTimeKind.Utc)
        {
            return Result<ServiceCategory>.Failure(new Error("marketplace.service_category.updated_utc_required", "Service category updates must use UTC."));
        }

        return Result<ServiceCategory>.Success(new ServiceCategory(
            id.Trim(),
            name.Trim(),
            NormalizeSlug(slug),
            NormalizeOptional(parentCategoryId),
            isActive,
            NormalizeOptional(vertical),
            NormalizeTags(tags),
            sortOrder,
            createdUtc,
            updatedUtc));
    }

    public Result UpdateDetails(
        string name,
        string slug,
        string? parentCategoryId,
        string? vertical,
        IEnumerable<string> updatedTags,
        int sortOrder,
        DateTime updatedUtc)
    {
        var validation = Validate(Id, name, slug, parentCategoryId, sortOrder, updatedUtc, "updated");
        if (validation.IsFailure)
        {
            return validation;
        }

        Name = name.Trim();
        Slug = NormalizeSlug(slug);
        ParentCategoryId = NormalizeOptional(parentCategoryId);
        Vertical = NormalizeOptional(vertical);
        SortOrder = sortOrder;
        tags.Clear();
        tags.AddRange(NormalizeTags(updatedTags));
        UpdatedUtc = updatedUtc;
        return Result.Success();
    }

    public Result SetActive(bool isActive, DateTime updatedUtc)
    {
        if (updatedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("marketplace.service_category.updated_utc_required", "Service category updates must use UTC."));
        }

        IsActive = isActive;
        UpdatedUtc = updatedUtc;
        return Result.Success();
    }

    private static Result Validate(string id, string name, string slug, string? parentCategoryId, int sortOrder, DateTime utc, string operation)
    {
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(slug))
        {
            return Result.Failure(new Error("marketplace.service_category.required", "Service category id, name, and slug are required."));
        }

        if (utc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error($"marketplace.service_category.{operation}_utc_required", "Service category timestamps must use UTC."));
        }

        if (sortOrder < 0)
        {
            return Result.Failure(new Error("marketplace.service_category.sort_order_invalid", "Service category sort order cannot be negative."));
        }

        if (!string.IsNullOrWhiteSpace(parentCategoryId) && string.Equals(id.Trim(), parentCategoryId.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return Result.Failure(new Error("marketplace.service_category.parent_invalid", "A service category cannot reference itself as its parent."));
        }

        return Result.Success();
    }

    private static string NormalizeSlug(string slug) => slug.Trim().ToLowerInvariant();
    private static string? NormalizeOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static IReadOnlyCollection<string> NormalizeTags(IEnumerable<string> values)
        => values
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value.Trim().ToLowerInvariant())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(value => value, StringComparer.OrdinalIgnoreCase)
            .ToArray();
}

public sealed class ServiceOffering
{
    private readonly List<string> searchTags = [];

    private ServiceOffering(
        string id,
        string providerId,
        string categoryId,
        string title,
        string description,
        ServiceOfferingPricingModel pricingModel,
        decimal? basePrice,
        decimal? minPrice,
        decimal? maxPrice,
        string currency,
        int? estimatedDurationMinutes,
        ZoneApplicabilityMode zoneApplicabilityMode,
        AvailabilityApplicabilityMode availabilityApplicabilityMode,
        bool instantBookEligible,
        bool quoteRequired,
        ServiceOfferingStatus status,
        IEnumerable<string> searchTags,
        DateTime createdUtc,
        DateTime updatedUtc,
        DateTime? publishedUtc)
    {
        Id = id;
        ProviderId = providerId;
        CategoryId = categoryId;
        Title = title;
        Description = description;
        PricingModel = pricingModel;
        BasePrice = basePrice;
        MinPrice = minPrice;
        MaxPrice = maxPrice;
        Currency = currency;
        EstimatedDurationMinutes = estimatedDurationMinutes;
        ZoneApplicabilityMode = zoneApplicabilityMode;
        AvailabilityApplicabilityMode = availabilityApplicabilityMode;
        InstantBookEligible = instantBookEligible;
        QuoteRequired = quoteRequired;
        Status = status;
        this.searchTags.AddRange(searchTags);
        CreatedUtc = createdUtc;
        UpdatedUtc = updatedUtc;
        PublishedUtc = publishedUtc;
    }

    public string Id { get; }
    public string ProviderId { get; }
    public string CategoryId { get; private set; }
    public string Title { get; private set; }
    public string Description { get; private set; }
    public ServiceOfferingPricingModel PricingModel { get; private set; }
    public decimal? BasePrice { get; private set; }
    public decimal? MinPrice { get; private set; }
    public decimal? MaxPrice { get; private set; }
    public string Currency { get; private set; }
    public int? EstimatedDurationMinutes { get; private set; }
    public ZoneApplicabilityMode ZoneApplicabilityMode { get; private set; }
    public AvailabilityApplicabilityMode AvailabilityApplicabilityMode { get; private set; }
    public bool InstantBookEligible { get; private set; }
    public bool QuoteRequired { get; private set; }
    public ServiceOfferingStatus Status { get; private set; }
    public IReadOnlyCollection<string> SearchTags => searchTags;
    public DateTime CreatedUtc { get; }
    public DateTime UpdatedUtc { get; private set; }
    public DateTime? PublishedUtc { get; private set; }
    public bool IsSearchable => Status == ServiceOfferingStatus.Active;

    public static Result<ServiceOffering> Create(
        string id,
        string providerId,
        string categoryId,
        string title,
        string description,
        ServiceOfferingPricingModel pricingModel,
        decimal? basePrice,
        decimal? minPrice,
        decimal? maxPrice,
        string currency,
        int? estimatedDurationMinutes,
        ZoneApplicabilityMode zoneApplicabilityMode,
        AvailabilityApplicabilityMode availabilityApplicabilityMode,
        bool instantBookEligible,
        bool quoteRequired,
        IEnumerable<string> searchTags,
        DateTime createdUtc)
    {
        var validation = Validate(
            id,
            providerId,
            categoryId,
            title,
            description,
            pricingModel,
            basePrice,
            minPrice,
            maxPrice,
            currency,
            estimatedDurationMinutes,
            instantBookEligible,
            quoteRequired,
            createdUtc,
            "created");

        if (validation.IsFailure)
        {
            return Result<ServiceOffering>.Failure(validation.Error!);
        }

        return Result<ServiceOffering>.Success(new ServiceOffering(
            id.Trim(),
            providerId.Trim(),
            categoryId.Trim(),
            title.Trim(),
            description.Trim(),
            pricingModel,
            basePrice,
            minPrice,
            maxPrice,
            NormalizeCurrency(currency),
            estimatedDurationMinutes,
            zoneApplicabilityMode,
            availabilityApplicabilityMode,
            instantBookEligible,
            quoteRequired,
            ServiceOfferingStatus.Draft,
            NormalizeTags(searchTags),
            createdUtc,
            createdUtc,
            null));
    }

    public static Result<ServiceOffering> Rehydrate(
        string id,
        string providerId,
        string categoryId,
        string title,
        string description,
        ServiceOfferingPricingModel pricingModel,
        decimal? basePrice,
        decimal? minPrice,
        decimal? maxPrice,
        string currency,
        int? estimatedDurationMinutes,
        ZoneApplicabilityMode zoneApplicabilityMode,
        AvailabilityApplicabilityMode availabilityApplicabilityMode,
        bool instantBookEligible,
        bool quoteRequired,
        ServiceOfferingStatus status,
        IEnumerable<string> searchTags,
        DateTime createdUtc,
        DateTime updatedUtc,
        DateTime? publishedUtc)
    {
        var validation = Validate(
            id,
            providerId,
            categoryId,
            title,
            description,
            pricingModel,
            basePrice,
            minPrice,
            maxPrice,
            currency,
            estimatedDurationMinutes,
            instantBookEligible,
            quoteRequired,
            createdUtc,
            "created");

        if (validation.IsFailure)
        {
            return Result<ServiceOffering>.Failure(validation.Error!);
        }

        if (updatedUtc.Kind != DateTimeKind.Utc || (publishedUtc.HasValue && publishedUtc.Value.Kind != DateTimeKind.Utc))
        {
            return Result<ServiceOffering>.Failure(new Error("marketplace.service_offering.updated_utc_required", "Service offering timestamps must use UTC."));
        }

        return Result<ServiceOffering>.Success(new ServiceOffering(
            id.Trim(),
            providerId.Trim(),
            categoryId.Trim(),
            title.Trim(),
            description.Trim(),
            pricingModel,
            basePrice,
            minPrice,
            maxPrice,
            NormalizeCurrency(currency),
            estimatedDurationMinutes,
            zoneApplicabilityMode,
            availabilityApplicabilityMode,
            instantBookEligible,
            quoteRequired,
            status,
            NormalizeTags(searchTags),
            createdUtc,
            updatedUtc,
            publishedUtc));
    }

    public Result UpdateDetails(
        string categoryId,
        string title,
        string description,
        ServiceOfferingPricingModel pricingModel,
        decimal? basePrice,
        decimal? minPrice,
        decimal? maxPrice,
        string currency,
        int? estimatedDurationMinutes,
        ZoneApplicabilityMode zoneApplicabilityMode,
        AvailabilityApplicabilityMode availabilityApplicabilityMode,
        bool instantBookEligible,
        bool quoteRequired,
        IEnumerable<string> updatedSearchTags,
        DateTime updatedUtc)
    {
        if (Status == ServiceOfferingStatus.Archived)
        {
            return Result.Failure(new Error("marketplace.service_offering.archived", "Archived offerings cannot be modified."));
        }

        var validation = Validate(
            Id,
            ProviderId,
            categoryId,
            title,
            description,
            pricingModel,
            basePrice,
            minPrice,
            maxPrice,
            currency,
            estimatedDurationMinutes,
            instantBookEligible,
            quoteRequired,
            updatedUtc,
            "updated");

        if (validation.IsFailure)
        {
            return validation;
        }

        CategoryId = categoryId.Trim();
        Title = title.Trim();
        Description = description.Trim();
        PricingModel = pricingModel;
        BasePrice = basePrice;
        MinPrice = minPrice;
        MaxPrice = maxPrice;
        Currency = NormalizeCurrency(currency);
        EstimatedDurationMinutes = estimatedDurationMinutes;
        ZoneApplicabilityMode = zoneApplicabilityMode;
        AvailabilityApplicabilityMode = availabilityApplicabilityMode;
        InstantBookEligible = instantBookEligible;
        QuoteRequired = quoteRequired;
        searchTags.Clear();
        searchTags.AddRange(NormalizeTags(updatedSearchTags));
        UpdatedUtc = updatedUtc;
        return Result.Success();
    }

    public Result Activate(DateTime activatedUtc)
    {
        if (activatedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("marketplace.service_offering.updated_utc_required", "Service offering timestamps must use UTC."));
        }

        if (Status == ServiceOfferingStatus.Archived)
        {
            return Result.Failure(new Error("marketplace.service_offering.archived", "Archived offerings cannot be reactivated."));
        }

        Status = ServiceOfferingStatus.Active;
        PublishedUtc ??= activatedUtc;
        UpdatedUtc = activatedUtc;
        return Result.Success();
    }

    public Result Deactivate(DateTime updatedUtc)
    {
        if (updatedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("marketplace.service_offering.updated_utc_required", "Service offering timestamps must use UTC."));
        }

        if (Status != ServiceOfferingStatus.Active)
        {
            return Result.Failure(new Error("marketplace.service_offering.invalid_state", "Only active offerings can be deactivated."));
        }

        Status = ServiceOfferingStatus.Inactive;
        UpdatedUtc = updatedUtc;
        return Result.Success();
    }

    public Result Archive(DateTime updatedUtc)
    {
        if (updatedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("marketplace.service_offering.updated_utc_required", "Service offering timestamps must use UTC."));
        }

        if (Status == ServiceOfferingStatus.Active)
        {
            return Result.Failure(new Error("marketplace.service_offering.invalid_state", "Active offerings must be deactivated before they can be archived."));
        }

        Status = ServiceOfferingStatus.Archived;
        UpdatedUtc = updatedUtc;
        return Result.Success();
    }

    private static Result Validate(
        string id,
        string providerId,
        string categoryId,
        string title,
        string description,
        ServiceOfferingPricingModel pricingModel,
        decimal? basePrice,
        decimal? minPrice,
        decimal? maxPrice,
        string currency,
        int? estimatedDurationMinutes,
        bool instantBookEligible,
        bool quoteRequired,
        DateTime utc,
        string operation)
    {
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(providerId) || string.IsNullOrWhiteSpace(categoryId) || string.IsNullOrWhiteSpace(title))
        {
            return Result.Failure(new Error("marketplace.service_offering.required", "Service offering id, provider id, category id, and title are required."));
        }

        if (utc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error($"marketplace.service_offering.{operation}_utc_required", "Service offering timestamps must use UTC."));
        }

        if (string.IsNullOrWhiteSpace(description) || description.Trim().Length < 24)
        {
            return Result.Failure(new Error("marketplace.service_offering.description_invalid", "Service offering descriptions must contain enough detail for discovery."));
        }

        if (string.IsNullOrWhiteSpace(currency) || currency.Trim().Length != 3)
        {
            return Result.Failure(new Error("marketplace.service_offering.currency_invalid", "A three-letter currency code is required."));
        }

        if (estimatedDurationMinutes.HasValue && estimatedDurationMinutes.Value <= 0)
        {
            return Result.Failure(new Error("marketplace.service_offering.duration_invalid", "Estimated duration must be greater than zero when provided."));
        }

        if (instantBookEligible && quoteRequired)
        {
            return Result.Failure(new Error("marketplace.service_offering.mode_invalid", "An offering cannot require a quote and instant booking at the same time."));
        }

        if (basePrice.HasValue && basePrice.Value < 0m || minPrice.HasValue && minPrice.Value < 0m || maxPrice.HasValue && maxPrice.Value < 0m)
        {
            return Result.Failure(new Error("marketplace.service_offering.price_invalid", "Pricing amounts cannot be negative."));
        }

        return pricingModel switch
        {
            ServiceOfferingPricingModel.Fixed or ServiceOfferingPricingModel.Hourly when !basePrice.HasValue
                => Result.Failure(new Error("marketplace.service_offering.price_required", "Fixed and hourly offerings require a base price.")),
            ServiceOfferingPricingModel.Fixed or ServiceOfferingPricingModel.Hourly when minPrice.HasValue || maxPrice.HasValue
                => Result.Failure(new Error("marketplace.service_offering.price_invalid", "Fixed and hourly offerings cannot define a price range.")),
            ServiceOfferingPricingModel.Range when !minPrice.HasValue || !maxPrice.HasValue
                => Result.Failure(new Error("marketplace.service_offering.price_required", "Range offerings require a minimum and maximum price.")),
            ServiceOfferingPricingModel.Range when basePrice.HasValue
                => Result.Failure(new Error("marketplace.service_offering.price_invalid", "Range offerings cannot define a fixed base price.")),
            ServiceOfferingPricingModel.Range when minPrice > maxPrice
                => Result.Failure(new Error("marketplace.service_offering.price_invalid", "Minimum price cannot exceed maximum price.")),
            ServiceOfferingPricingModel.CustomQuote when basePrice.HasValue || minPrice.HasValue || maxPrice.HasValue
                => Result.Failure(new Error("marketplace.service_offering.price_invalid", "Custom quote offerings cannot define fixed pricing values.")),
            ServiceOfferingPricingModel.CustomQuote when !quoteRequired
                => Result.Failure(new Error("marketplace.service_offering.mode_invalid", "Custom quote offerings must require a quote.")),
            _ => Result.Success()
        };
    }

    private static string NormalizeCurrency(string currency) => currency.Trim().ToUpperInvariant();
    private static IReadOnlyCollection<string> NormalizeTags(IEnumerable<string> values)
        => values
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value.Trim().ToLowerInvariant())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(value => value, StringComparer.OrdinalIgnoreCase)
            .ToArray();
}

public enum ServiceOfferingPricingModel
{
    Fixed = 1,
    Range = 2,
    Hourly = 3,
    CustomQuote = 4
}

public enum ServiceOfferingStatus
{
    Draft = 1,
    Active = 2,
    Inactive = 3,
    Archived = 4
}

public enum ZoneApplicabilityMode
{
    ProviderCoverage = 1,
    OfferingSpecific = 2
}

public enum AvailabilityApplicabilityMode
{
    ProviderAvailability = 1,
    RequestRequired = 2
}
