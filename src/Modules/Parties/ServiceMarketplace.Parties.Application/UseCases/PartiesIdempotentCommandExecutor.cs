using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using ServiceMarketplace.Parties.Application.Abstractions;
using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.Parties.Application.UseCases;

public sealed class PartiesIdempotentCommandExecutor(
    IPartyCommandIdempotencyRepository idempotencyRepository,
    TimeProvider timeProvider)
{
    public async Task<Result<TResponse>> ExecuteAsync<TRequest, TResponse>(
        string operationName,
        string? idempotencyKey,
        TRequest request,
        Func<CancellationToken, Task<Result<TResponse>>> operation,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            return Result<TResponse>.Failure(new Error("parties.idempotency.required", "An idempotency key is required for this operation."));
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

        Result<TResponse> response;
        try
        {
            response = await operation(cancellationToken);
        }
        catch (Exception exception)
        {
            response = Result<TResponse>.Failure(new Error("parties.idempotency.execution_failed", exception.Message));
        }

        await idempotencyRepository.CompleteAsync(
            operationName,
            normalizedKey,
            response.IsSuccess ? PartyCommandIdempotencyState.Succeeded : PartyCommandIdempotencyState.Failed,
            MapStatusCode(response.Error),
            SerializeEnvelope(response),
            timeProvider.GetUtcNow().UtcDateTime,
            cancellationToken);

        return response;
    }

    private static Result<TResponse> ReplayOrReject<TResponse>(PartyCommandIdempotencyRecord existing, string requestHash)
    {
        if (!string.Equals(existing.RequestHash, requestHash, StringComparison.Ordinal))
        {
            return Result<TResponse>.Failure(new Error("parties.idempotency.conflict", "The idempotency key was already used with a different request payload."));
        }

        if (existing.State == PartyCommandIdempotencyState.Pending)
        {
            return Result<TResponse>.Failure(new Error("parties.idempotency.in_progress", "The request is already being processed."));
        }

        var envelope = JsonSerializer.Deserialize<CachedResultEnvelope<TResponse>>(existing.ResponsePayload, SerializerOptions);
        if (envelope is null)
        {
            return Result<TResponse>.Failure(new Error("parties.idempotency.cache_invalid", "The cached idempotent response could not be read."));
        }

        if (envelope.Error is null || envelope.Error == Error.None)
        {
            if (envelope.Value is null)
            {
                return Result<TResponse>.Failure(new Error("parties.idempotency.cache_invalid", "The cached idempotent response did not include a result payload."));
            }

            return Result<TResponse>.Success(envelope.Value);
        }

        return Result<TResponse>.Failure(envelope.Error);
    }

    private static int MapStatusCode(Error? error)
        => error is null
            ? StatusCodes.Status200OK
            : error.Code switch
            {
                var code when code.EndsWith("missing", StringComparison.OrdinalIgnoreCase) => StatusCodes.Status404NotFound,
                var code when code.EndsWith("in_use", StringComparison.OrdinalIgnoreCase) => StatusCodes.Status409Conflict,
                var code when code.Contains("conflict", StringComparison.OrdinalIgnoreCase) => StatusCodes.Status409Conflict,
                var code when code.EndsWith("in_progress", StringComparison.OrdinalIgnoreCase) => StatusCodes.Status409Conflict,
                var code when code.EndsWith("execution_failed", StringComparison.OrdinalIgnoreCase) => StatusCodes.Status500InternalServerError,
                var code when code.EndsWith("cache_invalid", StringComparison.OrdinalIgnoreCase) => StatusCodes.Status500InternalServerError,
                _ => StatusCodes.Status400BadRequest
            };

    private static string CreateRequestHash<TRequest>(TRequest request)
    {
        var payload = JsonSerializer.Serialize(request, SerializerOptions);
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexString(hash);
    }

    private static string SerializeEnvelope<TResponse>(Result<TResponse> response)
        => JsonSerializer.Serialize(new CachedResultEnvelope<TResponse>(response.Value, response.IsSuccess ? null : response.Error), SerializerOptions);

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private sealed record CachedResultEnvelope<TResponse>(TResponse? Value, Error? Error);
}