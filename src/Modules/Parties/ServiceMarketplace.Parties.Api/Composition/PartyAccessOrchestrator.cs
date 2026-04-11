using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using ServiceMarketplace.Contracts.Identity;
using ServiceMarketplace.Contracts.Parties;
using ServiceMarketplace.Contracts.Security;
using ServiceMarketplace.Identity.Application.Configuration;
using ServiceMarketplace.Identity.Application.UseCases;
using ServiceMarketplace.Parties.Application.Abstractions;
using ServiceMarketplace.Parties.Application.UseCases;
using ServiceMarketplace.Parties.Domain;
using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.Parties.Api.Composition;

public sealed class PartyAccessOrchestrator(
    IUserRepository userRepository,
    IProviderProfileRepository providerProfileRepository,
    IPartyCommandIdempotencyRepository idempotencyRepository,
    RegisterCustomerPartyHandler registerCustomerPartyHandler,
    RegisterProviderPartyHandler registerProviderPartyHandler,
    BootstrapAdminPartyHandler bootstrapAdminPartyHandler,
    ProvisionAccessAccountHandler provisionAccessAccountHandler,
    IOptions<IdentityAccessOptions> identityAccessOptions,
    TimeProvider timeProvider)
{
    public Task<ApiOperationResult<PartyProfileResponse>> RegisterCustomerAsync(RegisterCustomerRequest request, CancellationToken cancellationToken)
        => ExecuteIdempotentAsync(
            "parties.register.customer",
            request.IdempotencyKey,
            request,
            async ct =>
            {
                if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)
                {
                    return ApiOperationResult<PartyProfileResponse>.Failure(StatusCodes.Status400BadRequest, new Error("identity.access_account.password_invalid", "Passwords must be at least 8 characters."));
                }

                var normalizedEmail = NormalizeEmail(request.Email);
                if (normalizedEmail is null)
                {
                    return ApiOperationResult<PartyProfileResponse>.Failure(StatusCodes.Status400BadRequest, new Error("parties.registration.customer.email_invalid", "A valid customer email address is required."));
                }

                if (await userRepository.GetByNormalizedEmailAsync(normalizedEmail, ct) is not null)
                {
                    return ApiOperationResult<PartyProfileResponse>.Failure(StatusCodes.Status409Conflict, new Error("parties.registration.customer.email_in_use", "A user with that email address already exists."));
                }

                var partyResult = await registerCustomerPartyHandler.HandleAsync(
                    new RegisterCustomerPartyCommand(
                        request.Email,
                        request.DisplayName,
                        new UpdateCustomerProfileRequest(request.DisplayName, true, false, true, "UTC", Array.Empty<AddressInput>())),
                    ct);

                if (partyResult.IsFailure)
                {
                    return FailureFromError<PartyProfileResponse>(partyResult.Error!);
                }

                var accessResult = await provisionAccessAccountHandler.HandleAsync(
                    new ProvisionAccessAccountCommand(partyResult.Value!.UserId, request.Email, request.Password, [SystemRoles.Customer]),
                    ct);

                if (accessResult.IsFailure)
                {
                    return FailureFromError<PartyProfileResponse>(accessResult.Error!);
                }

                return ApiOperationResult<PartyProfileResponse>.Success(StatusCodes.Status200OK, MapPartyProfileResponse(partyResult.Value!));
            },
            cancellationToken);

    public Task<ApiOperationResult<PartyProfileResponse>> RegisterProviderAsync(RegisterProviderRequest request, CancellationToken cancellationToken)
        => ExecuteIdempotentAsync(
            "parties.register.provider",
            request.IdempotencyKey,
            request,
            async ct =>
            {
                if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)
                {
                    return ApiOperationResult<PartyProfileResponse>.Failure(StatusCodes.Status400BadRequest, new Error("identity.access_account.password_invalid", "Passwords must be at least 8 characters."));
                }

                var normalizedEmail = NormalizeEmail(request.Email);
                if (normalizedEmail is null)
                {
                    return ApiOperationResult<PartyProfileResponse>.Failure(StatusCodes.Status400BadRequest, new Error("parties.registration.provider.email_invalid", "A valid provider email address is required."));
                }

                if (await userRepository.GetByNormalizedEmailAsync(normalizedEmail, ct) is not null)
                {
                    return ApiOperationResult<PartyProfileResponse>.Failure(StatusCodes.Status409Conflict, new Error("parties.registration.provider.email_in_use", "A user with that email address already exists."));
                }

                if (await providerProfileRepository.GetByPublicSlugAsync(request.PublicSlug, ct) is not null)
                {
                    return ApiOperationResult<PartyProfileResponse>.Failure(StatusCodes.Status409Conflict, new Error("parties.registration.provider.slug_in_use", "That provider public slug is already in use."));
                }

                var providerProfileRequest = new UpdateProviderProfileRequest(
                    request.DisplayName,
                    request.PublicSlug,
                    request.PublicDisplayName,
                    request.LegalBusinessName,
                    request.TaxResidenceCountryCode,
                    request.BusinessType,
                    Array.Empty<string>(),
                    new ProviderPricingBasisInput("Unspecified", null, null, null),
                    PayoutReadinessStatus.NotReady.ToString(),
                    Array.Empty<CoverageZoneInput>(),
                    Array.Empty<PortfolioItemInput>(),
                    Array.Empty<AvailabilityWindowInput>(),
                    Array.Empty<TimeRangeInput>());

                var partyResult = await registerProviderPartyHandler.HandleAsync(
                    new RegisterProviderPartyCommand(
                        request.Email,
                        request.DisplayName,
                        request.PublicSlug,
                        request.PublicDisplayName,
                        request.LegalBusinessName,
                        request.TaxResidenceCountryCode,
                        request.BusinessType,
                        providerProfileRequest),
                    ct);

                if (partyResult.IsFailure)
                {
                    return FailureFromError<PartyProfileResponse>(partyResult.Error!);
                }

                var accessResult = await provisionAccessAccountHandler.HandleAsync(
                    new ProvisionAccessAccountCommand(partyResult.Value!.UserId, request.Email, request.Password, [SystemRoles.Professional]),
                    ct);

                if (accessResult.IsFailure)
                {
                    return FailureFromError<PartyProfileResponse>(accessResult.Error!);
                }

                return ApiOperationResult<PartyProfileResponse>.Success(StatusCodes.Status200OK, MapPartyProfileResponse(partyResult.Value!));
            },
            cancellationToken);

    public Task<ApiOperationResult<PartyProfileResponse>> BootstrapAdminAsync(BootstrapAdminRequest request, CancellationToken cancellationToken)
        => ExecuteIdempotentAsync(
            "parties.bootstrap.admin",
            request.IdempotencyKey,
            request,
            async ct =>
            {
                if (!SecretsMatch(request.BootstrapSecret, identityAccessOptions.Value.AdminBootstrapSecret))
                {
                    return ApiOperationResult<PartyProfileResponse>.Failure(StatusCodes.Status403Forbidden, new Error("identity.bootstrap.secret_invalid", "The admin bootstrap secret is invalid."));
                }

                if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)
                {
                    return ApiOperationResult<PartyProfileResponse>.Failure(StatusCodes.Status400BadRequest, new Error("identity.access_account.password_invalid", "Passwords must be at least 8 characters."));
                }

                var normalizedEmail = NormalizeEmail(request.Email);
                if (normalizedEmail is null)
                {
                    return ApiOperationResult<PartyProfileResponse>.Failure(StatusCodes.Status400BadRequest, new Error("parties.bootstrap_admin.email_invalid", "A valid admin email address is required."));
                }

                if (await userRepository.GetByNormalizedEmailAsync(normalizedEmail, ct) is not null)
                {
                    return ApiOperationResult<PartyProfileResponse>.Failure(StatusCodes.Status409Conflict, new Error("parties.bootstrap_admin.email_in_use", "A user with that email address already exists."));
                }

                var partyResult = await bootstrapAdminPartyHandler.HandleAsync(new BootstrapAdminPartyCommand(request.Email, request.DisplayName), ct);
                if (partyResult.IsFailure)
                {
                    return FailureFromError<PartyProfileResponse>(partyResult.Error!);
                }

                var accessResult = await provisionAccessAccountHandler.HandleAsync(
                    new ProvisionAccessAccountCommand(partyResult.Value!.UserId, request.Email, request.Password, [SystemRoles.PlatformAdmin]),
                    ct);

                if (accessResult.IsFailure)
                {
                    return FailureFromError<PartyProfileResponse>(accessResult.Error!);
                }

                return ApiOperationResult<PartyProfileResponse>.Success(StatusCodes.Status200OK, MapPartyProfileResponse(partyResult.Value!));
            },
            cancellationToken);

    private async Task<ApiOperationResult<TResponse>> ExecuteIdempotentAsync<TResponse>(
        string operationName,
        string? idempotencyKey,
        object request,
        Func<CancellationToken, Task<ApiOperationResult<TResponse>>> operation,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            return ApiOperationResult<TResponse>.Failure(StatusCodes.Status400BadRequest, new Error("parties.idempotency.required", "An idempotency key is required for this operation."));
        }

        var normalizedKey = idempotencyKey.Trim();
        var requestHash = CreateRequestHash(request);
        var existing = await idempotencyRepository.GetAsync(operationName, normalizedKey, cancellationToken);
        if (existing is not null)
        {
            return ReplayOrReject<TResponse>(existing, requestHash);
        }

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var started = await idempotencyRepository.TryStartAsync(operationName, normalizedKey, requestHash, utcNow, cancellationToken);
        if (!started)
        {
            existing = await idempotencyRepository.GetAsync(operationName, normalizedKey, cancellationToken);
            if (existing is not null)
            {
                return ReplayOrReject<TResponse>(existing, requestHash);
            }
        }

        ApiOperationResult<TResponse> response;
        try
        {
            response = await operation(cancellationToken);
        }
        catch (Exception exception)
        {
            response = ApiOperationResult<TResponse>.Failure(StatusCodes.Status500InternalServerError, new Error("parties.idempotency.execution_failed", exception.Message));
        }

        await idempotencyRepository.CompleteAsync(
            operationName,
            normalizedKey,
            response.IsSuccess ? PartyCommandIdempotencyState.Succeeded : PartyCommandIdempotencyState.Failed,
            response.StatusCode,
            SerializeEnvelope(response),
            timeProvider.GetUtcNow().UtcDateTime,
            cancellationToken);

        return response;
    }

    private static ApiOperationResult<TResponse> ReplayOrReject<TResponse>(PartyCommandIdempotencyRecord existing, string requestHash)
    {
        if (!string.Equals(existing.RequestHash, requestHash, StringComparison.Ordinal))
        {
            return ApiOperationResult<TResponse>.Failure(StatusCodes.Status409Conflict, new Error("parties.idempotency.conflict", "The idempotency key was already used with a different request payload."));
        }

        if (existing.State == PartyCommandIdempotencyState.Pending)
        {
            return ApiOperationResult<TResponse>.Failure(StatusCodes.Status409Conflict, new Error("parties.idempotency.in_progress", "The request is already being processed."));
        }

        var envelope = JsonSerializer.Deserialize<CachedApiEnvelope<TResponse>>(existing.ResponsePayload, SerializerOptions);
        if (envelope is null)
        {
            return ApiOperationResult<TResponse>.Failure(StatusCodes.Status500InternalServerError, new Error("parties.idempotency.cache_invalid", "The cached idempotent response could not be read."));
        }

        return envelope.Error is null
            ? ApiOperationResult<TResponse>.Success(envelope.StatusCode, envelope.Value!)
            : ApiOperationResult<TResponse>.Failure(envelope.StatusCode, envelope.Error);
    }

    private static PartyProfileResponse MapPartyProfileResponse(PartyProfileSnapshot snapshot)
        => new(snapshot.UserId, snapshot.Email, snapshot.DisplayName, snapshot.CustomerProfileId, snapshot.ProviderProfileId, snapshot.PublicSlug, snapshot.PublicDisplayName, snapshot.IsProviderVisible);

    private static ApiOperationResult<TResponse> FailureFromError<TResponse>(Error error)
    {
        var statusCode = error.Code switch
        {
            var code when code.EndsWith("missing", StringComparison.OrdinalIgnoreCase) => StatusCodes.Status404NotFound,
            var code when code.EndsWith("in_use", StringComparison.OrdinalIgnoreCase) => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest
        };

        return ApiOperationResult<TResponse>.Failure(statusCode, error);
    }

    private static string? NormalizeEmail(string? email)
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

    private static bool SecretsMatch(string providedSecret, string expectedSecret)
    {
        if (string.IsNullOrWhiteSpace(providedSecret) || string.IsNullOrWhiteSpace(expectedSecret))
        {
            return false;
        }

        var providedBytes = Encoding.UTF8.GetBytes(providedSecret.Trim());
        var expectedBytes = Encoding.UTF8.GetBytes(expectedSecret.Trim());
        return CryptographicOperations.FixedTimeEquals(providedBytes, expectedBytes);
    }

    private static string CreateRequestHash(object request)
    {
        var payload = JsonSerializer.Serialize(request, SerializerOptions);
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexString(hash);
    }

    private static string SerializeEnvelope<TResponse>(ApiOperationResult<TResponse> response)
        => JsonSerializer.Serialize(new CachedApiEnvelope<TResponse>(response.StatusCode, response.Value, response.Error), SerializerOptions);

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private sealed record CachedApiEnvelope<TResponse>(int StatusCode, TResponse? Value, Error? Error);
}

public sealed record ApiOperationResult<TResponse>(int StatusCode, TResponse? Value, Error? Error)
{
    public bool IsSuccess => Error is null;

    public static ApiOperationResult<TResponse> Success(int statusCode, TResponse value) => new(statusCode, value, null);
    public static ApiOperationResult<TResponse> Failure(int statusCode, Error error) => new(statusCode, default, error);
}


