namespace ServiceMarketplace.Contracts.Parties;

public sealed record RegisterCustomerRequest(
    string Email,
    string Password,
    string DisplayName,
    string? IdempotencyKey);

public sealed record RegisterProviderRequest(
    string Email,
    string Password,
    string DisplayName,
    string PublicSlug,
    string PublicDisplayName,
    string LegalBusinessName,
    string TaxResidenceCountryCode,
    string BusinessType,
    string? IdempotencyKey);

public sealed record BootstrapAdminRequest(
    string Email,
    string Password,
    string DisplayName,
    string BootstrapSecret,
    string? IdempotencyKey);

public sealed record AddressInput(
    string Id,
    string Line1,
    string? Line2,
    string City,
    string Region,
    string PostalCode,
    string CountryCode,
    string AddressType);

public sealed record CoverageZoneInput(
    string ZoneCode,
    string DisplayName,
    decimal Latitude,
    decimal Longitude,
    int RadiusKilometers);

public sealed record PortfolioItemInput(
    string Id,
    string Title,
    string Summary);

public sealed record AvailabilityWindowInput(
    DayOfWeek DayOfWeek,
    TimeOnly StartsAtLocalTime,
    TimeOnly EndsAtLocalTime);

public sealed record TimeRangeInput(
    DateTime StartsAtUtc,
    DateTime EndsAtUtc);

public sealed record UpdateCustomerProfileRequest(
    string DisplayName,
    bool EmailEnabled,
    bool SmsEnabled,
    bool PushEnabled,
    string TimeZoneId,
    AddressInput[] Addresses);

public sealed record UpdateProviderProfileRequest(
    string DisplayName,
    string PublicSlug,
    string PublicDisplayName,
    CoverageZoneInput[] CoverageZones,
    PortfolioItemInput[] PortfolioItems,
    AvailabilityWindowInput[] WeeklyWindows,
    TimeRangeInput[] BlockedPeriods);

public sealed record PartyProfileResponse(
    string UserId,
    string Email,
    string DisplayName,
    string? CustomerProfileId,
    string? ProviderProfileId,
    string? PublicSlug,
    string? PublicDisplayName,
    bool IsProviderVisible);

public sealed record CurrentUserProfileResponse(
    string UserId,
    string Email,
    string DisplayName,
    string? CustomerProfileId,
    string? ProviderProfileId,
    string[] Roles,
    string[] Permissions,
    bool EmailVerified,
    string? PublicSlug,
    string? PublicDisplayName,
    bool IsProviderVisible);
