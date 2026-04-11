using ServiceMarketplace.Contracts.Parties;
using ServiceMarketplace.Parties.Application.Abstractions;
using ServiceMarketplace.Parties.Domain;
using ServiceMarketplace.SharedKernel.Primitives;
using ServiceMarketplace.SharedKernel.Results;
using ServiceMarketplace.SharedKernel.Security;

namespace ServiceMarketplace.Parties.Application.UseCases;

public sealed record RegisterCustomerPartyCommand(string Email, string DisplayName, UpdateCustomerProfileRequest Profile);
public sealed record RegisterProviderPartyCommand(string Email, string DisplayName, string PublicSlug, string PublicDisplayName, string LegalBusinessName, string TaxResidenceCountryCode, string BusinessType, UpdateProviderProfileRequest Profile);
public sealed record BootstrapAdminPartyCommand(string Email, string DisplayName);
public sealed record UpdateCustomerProfileCommand(string UserId, UpdateCustomerProfileRequest Profile);
public sealed record UpdateProviderProfileCommand(string UserId, UpdateProviderProfileRequest Profile);
public sealed record GetUserPartyProfileQuery(string UserId);

public sealed record PartyProfileSnapshot(
    string UserId,
    string Email,
    string DisplayName,
    string? CustomerProfileId,
    string? ProviderProfileId,
    string? PublicSlug,
    string? PublicDisplayName,
    bool IsProviderVisible);

public sealed class RegisterCustomerPartyHandler(IUserRepository userRepository, ICustomerProfileRepository customerProfileRepository, TimeProvider timeProvider)
{
    public async Task<Result<PartyProfileSnapshot>> HandleAsync(RegisterCustomerPartyCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.Email) || string.IsNullOrWhiteSpace(command.DisplayName))
        {
            return Result<PartyProfileSnapshot>.Failure(new Error("parties.registration.customer.required", "Customer registration requires an email address and display name."));
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var normalizedEmail = PartyProfileMapping.NormalizeEmail(command.Email);
        if (normalizedEmail is null)
        {
            return Result<PartyProfileSnapshot>.Failure(new Error("parties.registration.customer.email_invalid", "A valid customer email address is required."));
        }

        var user = await userRepository.GetByNormalizedEmailAsync(normalizedEmail, cancellationToken);
        if (user is null)
        {
            var createUserResult = User.Create(Guid.NewGuid().ToString("N"), command.Email, command.DisplayName, utcNow);
            if (createUserResult.IsFailure)
            {
                return Result<PartyProfileSnapshot>.Failure(createUserResult.Error!);
            }

            user = createUserResult.Value!;
            await userRepository.SaveAsync(user, cancellationToken);
        }

        var profile = await customerProfileRepository.GetByUserIdAsync(user.Id, cancellationToken);
        if (profile is null)
        {
            var createProfileResult = CustomerProfile.Create(Guid.NewGuid().ToString("N"), user.Id, command.DisplayName, PartyProfileMapping.MapContactPreference(command.Profile), utcNow);
            if (createProfileResult.IsFailure)
            {
                return Result<PartyProfileSnapshot>.Failure(createProfileResult.Error!);
            }

            profile = createProfileResult.Value!;
            var replaceAddressesResult = profile.ReplaceAddresses(PartyProfileMapping.MapAddresses(command.Profile.Addresses), utcNow);
            if (replaceAddressesResult.IsFailure)
            {
                return Result<PartyProfileSnapshot>.Failure(replaceAddressesResult.Error!);
            }

            await customerProfileRepository.SaveAsync(profile, cancellationToken);
        }

        return Result<PartyProfileSnapshot>.Success(new PartyProfileSnapshot(user.Id, user.Email, user.DisplayName, profile.Id, null, null, null, false));
    }
}

public sealed class RegisterProviderPartyHandler(IUserRepository userRepository, IProviderProfileRepository providerProfileRepository, TimeProvider timeProvider)
{
    public async Task<Result<PartyProfileSnapshot>> HandleAsync(RegisterProviderPartyCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.Email) || string.IsNullOrWhiteSpace(command.DisplayName) || string.IsNullOrWhiteSpace(command.PublicSlug) || string.IsNullOrWhiteSpace(command.PublicDisplayName))
        {
            return Result<PartyProfileSnapshot>.Failure(new Error("parties.registration.provider.required", "Provider registration requires email, display name, public slug, and public display name."));
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var normalizedEmail = PartyProfileMapping.NormalizeEmail(command.Email);
        if (normalizedEmail is null)
        {
            return Result<PartyProfileSnapshot>.Failure(new Error("parties.registration.provider.email_invalid", "A valid provider email address is required."));
        }

        var user = await userRepository.GetByNormalizedEmailAsync(normalizedEmail, cancellationToken);
        if (user is null)
        {
            var createUserResult = User.Create(Guid.NewGuid().ToString("N"), command.Email, command.DisplayName, utcNow);
            if (createUserResult.IsFailure)
            {
                return Result<PartyProfileSnapshot>.Failure(createUserResult.Error!);
            }

            user = createUserResult.Value!;
            await userRepository.SaveAsync(user, cancellationToken);
        }

        var existingBySlug = await providerProfileRepository.GetByPublicSlugAsync(command.PublicSlug, cancellationToken);
        if (existingBySlug is not null && !string.Equals(existingBySlug.UserId, user.Id, StringComparison.OrdinalIgnoreCase))
        {
            return Result<PartyProfileSnapshot>.Failure(new Error("parties.registration.provider.slug_in_use", "That provider public slug is already in use."));
        }

        var profile = await providerProfileRepository.GetByUserIdAsync(user.Id, cancellationToken);
        if (profile is null)
        {
            var createProfileResult = ProviderProfile.Create(
                Guid.NewGuid().ToString("N"),
                user.Id,
                new ProviderBusinessIdentity(command.LegalBusinessName, command.TaxResidenceCountryCode, command.BusinessType),
                command.PublicSlug,
                command.PublicDisplayName,
                utcNow);

            if (createProfileResult.IsFailure)
            {
                return Result<PartyProfileSnapshot>.Failure(createProfileResult.Error!);
            }

            profile = createProfileResult.Value!;
            var applyResult = PartyProfileMapping.ApplyProviderProfileChanges(profile, command.Profile, utcNow);
            if (applyResult.IsFailure)
            {
                return Result<PartyProfileSnapshot>.Failure(applyResult.Error!);
            }

            await providerProfileRepository.SaveAsync(profile, cancellationToken);
        }

        return Result<PartyProfileSnapshot>.Success(new PartyProfileSnapshot(user.Id, user.Email, user.DisplayName, null, profile.Id, profile.PublicSlug, profile.PublicDisplayName, profile.IsPubliclyVisible));
    }
}

public sealed class BootstrapAdminPartyHandler(IUserRepository userRepository, TimeProvider timeProvider)
{
    public async Task<Result<PartyProfileSnapshot>> HandleAsync(BootstrapAdminPartyCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.Email) || string.IsNullOrWhiteSpace(command.DisplayName))
        {
            return Result<PartyProfileSnapshot>.Failure(new Error("parties.bootstrap_admin.required", "Admin bootstrap requires an email address and display name."));
        }

        var normalizedEmail = PartyProfileMapping.NormalizeEmail(command.Email);
        if (normalizedEmail is null)
        {
            return Result<PartyProfileSnapshot>.Failure(new Error("parties.bootstrap_admin.email_invalid", "A valid admin email address is required."));
        }

        var user = await userRepository.GetByNormalizedEmailAsync(normalizedEmail, cancellationToken);
        if (user is null)
        {
            var createUserResult = User.Create(Guid.NewGuid().ToString("N"), command.Email, command.DisplayName, timeProvider.GetUtcNow().UtcDateTime);
            if (createUserResult.IsFailure)
            {
                return Result<PartyProfileSnapshot>.Failure(createUserResult.Error!);
            }

            user = createUserResult.Value!;
            await userRepository.SaveAsync(user, cancellationToken);
        }

        return Result<PartyProfileSnapshot>.Success(new PartyProfileSnapshot(user.Id, user.Email, user.DisplayName, null, null, null, null, false));
    }
}

public sealed class UpdateCustomerProfileHandler(IUserRepository userRepository, ICustomerProfileRepository customerProfileRepository, TimeProvider timeProvider)
{
    public async Task<Result<PartyProfileSnapshot>> HandleAsync(UpdateCustomerProfileCommand command, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(command.UserId, cancellationToken);
        if (user is null)
        {
            return Result<PartyProfileSnapshot>.Failure(new Error("parties.customer_profile.user_missing", "The user account could not be found."));
        }

        var profile = await customerProfileRepository.GetByUserIdAsync(command.UserId, cancellationToken);
        if (profile is null)
        {
            return Result<PartyProfileSnapshot>.Failure(new Error("parties.customer_profile.profile_missing", "The customer profile could not be found."));
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var renameUserResult = user.Rename(command.Profile.DisplayName, utcNow);
        if (renameUserResult.IsFailure)
        {
            return Result<PartyProfileSnapshot>.Failure(renameUserResult.Error!);
        }

        var renameProfileResult = profile.Rename(command.Profile.DisplayName, utcNow);
        if (renameProfileResult.IsFailure)
        {
            return Result<PartyProfileSnapshot>.Failure(renameProfileResult.Error!);
        }

        var updateContactResult = profile.UpdateContactPreference(PartyProfileMapping.MapContactPreference(command.Profile), utcNow);
        if (updateContactResult.IsFailure)
        {
            return Result<PartyProfileSnapshot>.Failure(updateContactResult.Error!);
        }

        var replaceAddressesResult = profile.ReplaceAddresses(PartyProfileMapping.MapAddresses(command.Profile.Addresses), utcNow);
        if (replaceAddressesResult.IsFailure)
        {
            return Result<PartyProfileSnapshot>.Failure(replaceAddressesResult.Error!);
        }

        await userRepository.SaveAsync(user, cancellationToken);
        await customerProfileRepository.SaveAsync(profile, cancellationToken);
        return Result<PartyProfileSnapshot>.Success(new PartyProfileSnapshot(user.Id, user.Email, user.DisplayName, profile.Id, null, null, null, false));
    }
}

public sealed class UpdateProviderProfileHandler(IUserRepository userRepository, IProviderProfileRepository providerProfileRepository, TimeProvider timeProvider)
{
    public async Task<Result<PartyProfileSnapshot>> HandleAsync(UpdateProviderProfileCommand command, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(command.UserId, cancellationToken);
        if (user is null)
        {
            return Result<PartyProfileSnapshot>.Failure(new Error("parties.provider_profile.user_missing", "The user account could not be found."));
        }

        var profile = await providerProfileRepository.GetByUserIdAsync(command.UserId, cancellationToken);
        if (profile is null)
        {
            return Result<PartyProfileSnapshot>.Failure(new Error("parties.provider_profile.profile_missing", "The provider profile could not be found."));
        }

        var existingBySlug = await providerProfileRepository.GetByPublicSlugAsync(command.Profile.PublicSlug, cancellationToken);
        if (existingBySlug is not null && !string.Equals(existingBySlug.UserId, command.UserId, StringComparison.OrdinalIgnoreCase))
        {
            return Result<PartyProfileSnapshot>.Failure(new Error("parties.provider_profile.slug_in_use", "That provider public slug is already in use."));
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var renameUserResult = user.Rename(command.Profile.DisplayName, utcNow);
        if (renameUserResult.IsFailure)
        {
            return Result<PartyProfileSnapshot>.Failure(renameUserResult.Error!);
        }

        var applyResult = PartyProfileMapping.ApplyProviderProfileChanges(profile, command.Profile, utcNow);
        if (applyResult.IsFailure)
        {
            return Result<PartyProfileSnapshot>.Failure(applyResult.Error!);
        }

        await userRepository.SaveAsync(user, cancellationToken);
        await providerProfileRepository.SaveAsync(profile, cancellationToken);
        return Result<PartyProfileSnapshot>.Success(new PartyProfileSnapshot(user.Id, user.Email, user.DisplayName, null, profile.Id, profile.PublicSlug, profile.PublicDisplayName, profile.IsPubliclyVisible));
    }
}

public sealed class GetUserPartyProfileHandler(IUserRepository userRepository, ICustomerProfileRepository customerProfileRepository, IProviderProfileRepository providerProfileRepository)
{
    public async Task<Result<PartyProfileSnapshot>> HandleAsync(GetUserPartyProfileQuery query, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(query.UserId))
        {
            return Result<PartyProfileSnapshot>.Failure(new Error("parties.current_user.user_id_required", "A user id is required."));
        }

        var user = await userRepository.GetByIdAsync(query.UserId, cancellationToken);
        if (user is null)
        {
            return Result<PartyProfileSnapshot>.Failure(new Error("parties.current_user.user_missing", "The user account could not be found."));
        }

        var customerProfile = await customerProfileRepository.GetByUserIdAsync(query.UserId, cancellationToken);
        var providerProfile = await providerProfileRepository.GetByUserIdAsync(query.UserId, cancellationToken);

        return Result<PartyProfileSnapshot>.Success(new PartyProfileSnapshot(
            user.Id,
            user.Email,
            user.DisplayName,
            customerProfile?.Id,
            providerProfile?.Id,
            providerProfile?.PublicSlug,
            providerProfile?.PublicDisplayName,
            providerProfile?.IsPubliclyVisible ?? false));
    }
}

public sealed class GetCurrentUserPartyProfileHandler(ICurrentUserAccessor currentUserAccessor, GetUserPartyProfileHandler getUserPartyProfileHandler)
{
    public Task<Result<PartyProfileSnapshot>> HandleAsync(CancellationToken cancellationToken)
    {
        var currentUser = currentUserAccessor.GetCurrentUser();
        if (!currentUser.IsAuthenticated || string.IsNullOrWhiteSpace(currentUser.UserId))
        {
            return Task.FromResult(Result<PartyProfileSnapshot>.Failure(new Error("parties.current_user.unauthenticated", "An authenticated user is required.")));
        }

        return getUserPartyProfileHandler.HandleAsync(new GetUserPartyProfileQuery(currentUser.UserId), cancellationToken);
    }
}

internal static class PartyProfileMapping
{
    public static Result ApplyProviderProfileChanges(ProviderProfile profile, UpdateProviderProfileRequest request, DateTime utcNow)
    {
        var pricingBasis = MapPricingBasis(request.PricingBasis);
        var availabilityProfile = MapAvailabilityProfile(request, utcNow);
        return profile.UpdateOnboarding(
            new ProviderBusinessIdentity(request.LegalBusinessName, request.TaxResidenceCountryCode, request.BusinessType),
            request.PublicSlug,
            request.PublicDisplayName,
            request.ServiceCategoryCodes,
            pricingBasis,
            MapCoverageZones(request.CoverageZones),
            availabilityProfile,
            MapPortfolioItems(request.PortfolioItems),
            MapPayoutReadiness(request.PayoutReadiness),
            utcNow);
    }

    public static ContactPreference MapContactPreference(UpdateCustomerProfileRequest request)
        => new(request.EmailEnabled, request.SmsEnabled, request.PushEnabled, string.IsNullOrWhiteSpace(request.TimeZoneId) ? "UTC" : request.TimeZoneId.Trim());

    public static IReadOnlyCollection<Address> MapAddresses(IEnumerable<AddressInput> addresses)
        => addresses.Select(address => new Address(
            string.IsNullOrWhiteSpace(address.Id) ? Guid.NewGuid().ToString("N") : address.Id,
            address.Line1,
            address.Line2,
            address.City,
            address.Region,
            address.PostalCode,
            address.CountryCode,
            Enum.TryParse<AddressType>(address.AddressType, true, out var addressType) ? addressType : throw new ArgumentOutOfRangeException(nameof(address.AddressType), $"Unsupported address type '{address.AddressType}'.")))
        .ToArray();

    public static IReadOnlyCollection<CoverageZone> MapCoverageZones(IEnumerable<CoverageZoneInput> coverageZones)
        => coverageZones.Select(zone => new CoverageZone(zone.ZoneCode, zone.DisplayName, new GeoPoint(zone.Latitude, zone.Longitude), zone.RadiusKilometers)).ToArray();

    public static IReadOnlyCollection<PortfolioItem> MapPortfolioItems(IEnumerable<PortfolioItemInput> portfolioItems)
        => portfolioItems.Select(item => new PortfolioItem(string.IsNullOrWhiteSpace(item.Id) ? Guid.NewGuid().ToString("N") : item.Id, item.Title, item.Summary)).ToArray();

    public static AvailabilityProfile MapAvailabilityProfile(UpdateProviderProfileRequest request, DateTime utcNow)
        => new(
            request.WeeklyWindows.Select(window => new RecurringAvailabilityWindow(window.DayOfWeek, window.StartsAtLocalTime, window.EndsAtLocalTime)).ToArray(),
            request.BlockedPeriods.Select(range => new UtcDateTimeRange(range.StartsAtUtc, range.EndsAtUtc)).ToArray(),
            utcNow);

    public static ProviderPricingBasis MapPricingBasis(ProviderPricingBasisInput input)
    {
        Money? startingPrice = null;
        if (input.StartingPriceAmount.HasValue && !string.IsNullOrWhiteSpace(input.StartingPriceCurrency))
        {
            startingPrice = new Money(input.StartingPriceAmount.Value, input.StartingPriceCurrency);
        }

        return new ProviderPricingBasis(input.PricingModel, startingPrice, input.UnitLabel);
    }

    public static PayoutReadinessStatus MapPayoutReadiness(string payoutReadiness)
        => Enum.TryParse<PayoutReadinessStatus>(payoutReadiness, true, out var status)
            ? status
            : throw new ArgumentOutOfRangeException(nameof(payoutReadiness), $"Unsupported payout readiness '{payoutReadiness}'.");

    public static UploadedDocumentType MapDocumentType(string documentType)
        => Enum.TryParse<UploadedDocumentType>(documentType, true, out var parsed)
            ? parsed
            : throw new ArgumentOutOfRangeException(nameof(documentType), $"Unsupported uploaded document type '{documentType}'.");

    public static string? NormalizeEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return null;
        }

        var trimmed = email.Trim();
        var separatorIndex = trimmed.IndexOf('@');
        if (separatorIndex <= 0 || separatorIndex == trimmed.Length - 1)
        {
            return null;
        }

        return trimmed.ToUpperInvariant();
    }
}
