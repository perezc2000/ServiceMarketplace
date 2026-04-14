using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using ServiceMarketplace.Booking.Api.Composition;
using ServiceMarketplace.Booking.Application;
using ServiceMarketplace.Booking.Application.Abstractions;
using ServiceMarketplace.Booking.Application.UseCases;
using ServiceMarketplace.Booking.Infrastructure;
using ServiceMarketplace.Contracts.Foundation;
using ServiceMarketplace.Contracts.Marketplace;
using ServiceMarketplace.Contracts.Reputation;
using ServiceMarketplace.Identity.Infrastructure;
using ServiceMarketplace.ServiceDefaults.Authentication;
using ServiceMarketplace.ServiceDefaults.Hosting;
using ServiceMarketplace.SharedKernel.Configuration;
using ServiceMarketplace.SharedKernel.Results;
using ServiceMarketplace.SharedKernel.Security;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceMarketplaceApiDefaults("booking-api");
var moduleApiOptions = builder.Services.BindModuleApiOptions(builder.Configuration, "booking");
builder.Services.AddOptions<PartiesBookingAccessOptions>()
    .Bind(builder.Configuration.GetSection("Modules:Parties:Api"))
    .Validate(options => !string.IsNullOrWhiteSpace(options.BaseUrl), "Parties API base URL is required.")
    .ValidateOnStart();
builder.Services.AddOptions<MarketplaceBookingAccessOptions>()
    .Bind(builder.Configuration.GetSection("Modules:Marketplace:Api"))
    .Validate(options => !string.IsNullOrWhiteSpace(options.BaseUrl), "Marketplace API base URL is required.")
    .ValidateOnStart();
builder.Services.AddHttpClient<PartiesBookingProjectionClient>();
builder.Services.AddHttpClient<MarketplaceBookingOfferingClient>();
builder.Services.AddBookingApplication();
builder.Services.AddIdentityInfrastructure(builder.Configuration);
builder.Services.AddBookingInfrastructure(builder.Configuration);

var app = builder.Build();
app.UseServiceMarketplaceApiDefaults();

var bookingGroup = app.MapGroup(moduleApiOptions.BasePath);

bookingGroup.MapGet("/foundation", [Authorize(Policy = AuthorizationPolicies.AuthenticatedUser)] (IOptions<SecurityOptions> securityOptions) =>
    Results.Ok(new ModuleFoundationResponse(
        "Booking",
        "ready",
        moduleApiOptions.BasePath,
        securityOptions.Value.AuthenticationScheme,
        AuthorizationPolicies.RequiredRoles[AuthorizationPolicies.AuthenticatedUser])));

bookingGroup.MapGet("/me/customer-bookings", [Authorize(Policy = AuthorizationPolicies.CustomerAccess)] async (
    HttpRequest request,
    PartiesBookingProjectionClient projectionClient,
    ListCustomerBookingsHandler handler,
    CancellationToken cancellationToken) =>
{
    var customerResult = await GetCustomerActorAsync(request, projectionClient, cancellationToken);
    if (customerResult.IsFailure)
    {
        return Failure(customerResult.Error!);
    }

    return ToResult(await handler.HandleAsync(new ListCustomerBookingsQuery(customerResult.Value!), cancellationToken));
});

bookingGroup.MapPost("/me/customer-bookings/instant", [Authorize(Policy = AuthorizationPolicies.CustomerAccess)] async (
    CreateInstantBookingRequest request,
    HttpRequest httpRequest,
    PartiesBookingProjectionClient projectionClient,
    MarketplaceBookingOfferingClient marketplaceClient,
    CreateInstantBookingHandler handler,
    CancellationToken cancellationToken) =>
{
    var customerResult = await GetCustomerActorAsync(httpRequest, projectionClient, cancellationToken);
    if (customerResult.IsFailure)
    {
        return Failure(customerResult.Error!);
    }

    var offeringResult = await marketplaceClient.GetInstantBookingOfferingSnapshotAsync(request.OfferingId, httpRequest.Headers.Authorization.ToString(), cancellationToken);
    if (offeringResult.IsFailure)
    {
        return Failure(offeringResult.Error!);
    }

    return ToResult(await handler.HandleAsync(new CreateInstantBookingCommand(customerResult.Value!, offeringResult.Value!, request), cancellationToken));
});

bookingGroup.MapGet("/me/customer-bookings/{bookingId}", [Authorize(Policy = AuthorizationPolicies.CustomerAccess)] async (
    string bookingId,
    HttpRequest request,
    PartiesBookingProjectionClient projectionClient,
    GetCustomerBookingDetailHandler handler,
    CancellationToken cancellationToken) =>
{
    var customerResult = await GetCustomerActorAsync(request, projectionClient, cancellationToken);
    if (customerResult.IsFailure)
    {
        return Failure(customerResult.Error!);
    }

    return ToResult(await handler.HandleAsync(new GetCustomerBookingDetailQuery(bookingId, customerResult.Value!), cancellationToken));
});

bookingGroup.MapGet("/me/customer-bookings/{bookingId}/review-context", [Authorize(Policy = AuthorizationPolicies.CustomerAccess)] async (
    string bookingId,
    HttpRequest request,
    PartiesBookingProjectionClient projectionClient,
    GetCustomerBookingReviewContextHandler handler,
    CancellationToken cancellationToken) =>
{
    var customerResult = await GetCustomerActorAsync(request, projectionClient, cancellationToken);
    if (customerResult.IsFailure)
    {
        return Failure(customerResult.Error!);
    }

    return ToResult(await handler.HandleAsync(new GetCustomerBookingReviewContextQuery(bookingId, customerResult.Value!), cancellationToken));
});

bookingGroup.MapPost("/me/customer-bookings/{bookingId}/confirm", [Authorize(Policy = AuthorizationPolicies.CustomerAccess)] async (
    string bookingId,
    ConfirmCustomerBookingRequest request,
    HttpRequest httpRequest,
    PartiesBookingProjectionClient projectionClient,
    ConfirmCustomerBookingHandler handler,
    CancellationToken cancellationToken) =>
{
    var customerResult = await GetCustomerActorAsync(httpRequest, projectionClient, cancellationToken);
    if (customerResult.IsFailure)
    {
        return Failure(customerResult.Error!);
    }

    return ToResult(await handler.HandleAsync(new ConfirmCustomerBookingCommand(bookingId, customerResult.Value!, request), cancellationToken));
});

bookingGroup.MapPost("/me/customer-bookings/{bookingId}/cancel", [Authorize(Policy = AuthorizationPolicies.CustomerAccess)] async (
    string bookingId,
    CancelBookingRequest request,
    HttpRequest httpRequest,
    PartiesBookingProjectionClient projectionClient,
    CancelCustomerBookingHandler handler,
    CancellationToken cancellationToken) =>
{
    var customerResult = await GetCustomerActorAsync(httpRequest, projectionClient, cancellationToken);
    if (customerResult.IsFailure)
    {
        return Failure(customerResult.Error!);
    }

    return ToResult(await handler.HandleAsync(new CancelCustomerBookingCommand(bookingId, customerResult.Value!, request), cancellationToken));
});

bookingGroup.MapPost("/me/customer-bookings/{bookingId}/reschedule", [Authorize(Policy = AuthorizationPolicies.CustomerAccess)] async (
    string bookingId,
    RescheduleBookingRequest request,
    HttpRequest httpRequest,
    PartiesBookingProjectionClient projectionClient,
    RequestCustomerBookingRescheduleHandler handler,
    CancellationToken cancellationToken) =>
{
    var customerResult = await GetCustomerActorAsync(httpRequest, projectionClient, cancellationToken);
    if (customerResult.IsFailure)
    {
        return Failure(customerResult.Error!);
    }

    return ToResult(await handler.HandleAsync(new RequestCustomerBookingRescheduleCommand(bookingId, customerResult.Value!, request), cancellationToken));
});

bookingGroup.MapPost("/me/customer-bookings/{bookingId}/reschedule/accept", [Authorize(Policy = AuthorizationPolicies.CustomerAccess)] async (
    string bookingId,
    HttpRequest httpRequest,
    PartiesBookingProjectionClient projectionClient,
    AcceptCustomerBookingRescheduleHandler handler,
    CancellationToken cancellationToken) =>
{
    var customerResult = await GetCustomerActorAsync(httpRequest, projectionClient, cancellationToken);
    if (customerResult.IsFailure)
    {
        return Failure(customerResult.Error!);
    }

    return ToResult(await handler.HandleAsync(new AcceptCustomerBookingRescheduleCommand(bookingId, customerResult.Value!, httpRequest.Headers["Idempotency-Key"].ToString()), cancellationToken));
});

bookingGroup.MapPost("/me/customer-bookings/{bookingId}/reschedule/decline", [Authorize(Policy = AuthorizationPolicies.CustomerAccess)] async (
    string bookingId,
    HttpRequest httpRequest,
    PartiesBookingProjectionClient projectionClient,
    DeclineCustomerBookingRescheduleHandler handler,
    CancellationToken cancellationToken) =>
{
    var customerResult = await GetCustomerActorAsync(httpRequest, projectionClient, cancellationToken);
    if (customerResult.IsFailure)
    {
        return Failure(customerResult.Error!);
    }

    return ToResult(await handler.HandleAsync(new DeclineCustomerBookingRescheduleCommand(bookingId, customerResult.Value!, httpRequest.Headers["Idempotency-Key"].ToString()), cancellationToken));
});
bookingGroup.MapGet("/me/provider-bookings", [Authorize(Policy = AuthorizationPolicies.ProfessionalAccess)] async (
    HttpRequest request,
    PartiesBookingProjectionClient projectionClient,
    ListProviderBookingsHandler handler,
    CancellationToken cancellationToken) =>
{
    var providerResult = await GetProviderProjectionAsync(request, projectionClient, cancellationToken);
    if (providerResult.IsFailure)
    {
        return Failure(providerResult.Error!);
    }

    return ToResult(await handler.HandleAsync(new ListProviderBookingsQuery(providerResult.Value!), cancellationToken));
});

bookingGroup.MapGet("/me/provider-bookings/{bookingId}", [Authorize(Policy = AuthorizationPolicies.ProfessionalAccess)] async (
    string bookingId,
    HttpRequest request,
    PartiesBookingProjectionClient projectionClient,
    GetProviderBookingDetailHandler handler,
    CancellationToken cancellationToken) =>
{
    var providerResult = await GetProviderProjectionAsync(request, projectionClient, cancellationToken);
    if (providerResult.IsFailure)
    {
        return Failure(providerResult.Error!);
    }

    return ToResult(await handler.HandleAsync(new GetProviderBookingDetailQuery(bookingId, providerResult.Value!), cancellationToken));
});

bookingGroup.MapPost("/me/provider-bookings/{bookingId}/accept", [Authorize(Policy = AuthorizationPolicies.ProfessionalAccess)] async (
    string bookingId,
    ProviderBookingDecisionRequest request,
    HttpRequest httpRequest,
    PartiesBookingProjectionClient projectionClient,
    AcceptProviderBookingHandler handler,
    CancellationToken cancellationToken) =>
{
    var providerResult = await GetProviderProjectionAsync(httpRequest, projectionClient, cancellationToken);
    if (providerResult.IsFailure)
    {
        return Failure(providerResult.Error!);
    }

    return ToResult(await handler.HandleAsync(new AcceptProviderBookingCommand(bookingId, providerResult.Value!, request), cancellationToken));
});

bookingGroup.MapPost("/me/provider-bookings/{bookingId}/reject", [Authorize(Policy = AuthorizationPolicies.ProfessionalAccess)] async (
    string bookingId,
    RejectBookingRequest request,
    HttpRequest httpRequest,
    PartiesBookingProjectionClient projectionClient,
    RejectProviderBookingHandler handler,
    CancellationToken cancellationToken) =>
{
    var providerResult = await GetProviderProjectionAsync(httpRequest, projectionClient, cancellationToken);
    if (providerResult.IsFailure)
    {
        return Failure(providerResult.Error!);
    }

    return ToResult(await handler.HandleAsync(new RejectProviderBookingCommand(bookingId, providerResult.Value!, request), cancellationToken));
});

bookingGroup.MapPost("/me/provider-bookings/{bookingId}/reschedule", [Authorize(Policy = AuthorizationPolicies.ProfessionalAccess)] async (
    string bookingId,
    RescheduleBookingRequest request,
    HttpRequest httpRequest,
    PartiesBookingProjectionClient projectionClient,
    RequestProviderBookingRescheduleHandler handler,
    CancellationToken cancellationToken) =>
{
    var providerResult = await GetProviderAvailabilityAsync(httpRequest, projectionClient, cancellationToken);
    if (providerResult.IsFailure)
    {
        return Failure(providerResult.Error!);
    }

    return ToResult(await handler.HandleAsync(new RequestProviderBookingRescheduleCommand(bookingId, providerResult.Value!, request), cancellationToken));
});

bookingGroup.MapPost("/me/provider-bookings/{bookingId}/reschedule/accept", [Authorize(Policy = AuthorizationPolicies.ProfessionalAccess)] async (
    string bookingId,
    HttpRequest httpRequest,
    PartiesBookingProjectionClient projectionClient,
    AcceptProviderBookingRescheduleHandler handler,
    CancellationToken cancellationToken) =>
{
    var providerResult = await GetProviderAvailabilityAsync(httpRequest, projectionClient, cancellationToken);
    if (providerResult.IsFailure)
    {
        return Failure(providerResult.Error!);
    }

    return ToResult(await handler.HandleAsync(new AcceptProviderBookingRescheduleCommand(bookingId, providerResult.Value!, httpRequest.Headers["Idempotency-Key"].ToString()), cancellationToken));
});

bookingGroup.MapPost("/me/provider-bookings/{bookingId}/reschedule/decline", [Authorize(Policy = AuthorizationPolicies.ProfessionalAccess)] async (
    string bookingId,
    HttpRequest httpRequest,
    PartiesBookingProjectionClient projectionClient,
    DeclineProviderBookingRescheduleHandler handler,
    CancellationToken cancellationToken) =>
{
    var providerResult = await GetProviderProjectionAsync(httpRequest, projectionClient, cancellationToken);
    if (providerResult.IsFailure)
    {
        return Failure(providerResult.Error!);
    }

    return ToResult(await handler.HandleAsync(new DeclineProviderBookingRescheduleCommand(bookingId, providerResult.Value!, httpRequest.Headers["Idempotency-Key"].ToString()), cancellationToken));
});

bookingGroup.MapPost("/me/provider-bookings/{bookingId}/start", [Authorize(Policy = AuthorizationPolicies.ProfessionalAccess)] async (
    string bookingId,
    HttpRequest httpRequest,
    PartiesBookingProjectionClient projectionClient,
    StartProviderBookingHandler handler,
    CancellationToken cancellationToken) =>
{
    var providerResult = await GetProviderProjectionAsync(httpRequest, projectionClient, cancellationToken);
    if (providerResult.IsFailure)
    {
        return Failure(providerResult.Error!);
    }

    return ToResult(await handler.HandleAsync(new StartProviderBookingCommand(bookingId, providerResult.Value!, httpRequest.Headers["Idempotency-Key"].ToString()), cancellationToken));
});

bookingGroup.MapPost("/me/provider-bookings/{bookingId}/evidence", [Authorize(Policy = AuthorizationPolicies.ProfessionalAccess)] async (
    string bookingId,
    UploadBookingEvidenceRequest request,
    HttpRequest httpRequest,
    PartiesBookingProjectionClient projectionClient,
    UploadProviderBookingEvidenceHandler handler,
    CancellationToken cancellationToken) =>
{
    var providerResult = await GetProviderProjectionAsync(httpRequest, projectionClient, cancellationToken);
    if (providerResult.IsFailure)
    {
        return Failure(providerResult.Error!);
    }

    return ToResult(await handler.HandleAsync(new UploadProviderBookingEvidenceCommand(bookingId, providerResult.Value!, request), cancellationToken));
});

bookingGroup.MapPost("/me/provider-bookings/{bookingId}/complete", [Authorize(Policy = AuthorizationPolicies.ProfessionalAccess)] async (
    string bookingId,
    CompleteBookingRequest request,
    HttpRequest httpRequest,
    PartiesBookingProjectionClient projectionClient,
    CompleteProviderBookingHandler handler,
    CancellationToken cancellationToken) =>
{
    var providerResult = await GetProviderProjectionAsync(httpRequest, projectionClient, cancellationToken);
    if (providerResult.IsFailure)
    {
        return Failure(providerResult.Error!);
    }

    return ToResult(await handler.HandleAsync(new CompleteProviderBookingCommand(bookingId, providerResult.Value!, request), cancellationToken));
});

bookingGroup.MapGet("/me/provider-booking-schedule", [Authorize(Policy = AuthorizationPolicies.ProfessionalAccess)] async (
    HttpRequest request,
    PartiesBookingProjectionClient projectionClient,
    GetProviderBookingScheduleHandler handler,
    CancellationToken cancellationToken) =>
{
    var providerResult = await GetProviderAvailabilityAsync(request, projectionClient, cancellationToken);
    if (providerResult.IsFailure)
    {
        return Failure(providerResult.Error!);
    }

    return ToResult(await handler.HandleAsync(new GetProviderBookingScheduleQuery(providerResult.Value!), cancellationToken));
});

bookingGroup.MapGet("/admin/bookings", [Authorize(Policy = AuthorizationPolicies.AdminAccess)] async (
    string? status,
    ListAdminBookingsHandler handler,
    CancellationToken cancellationToken) =>
    ToResult(await handler.HandleAsync(new ListAdminBookingsQuery(status), cancellationToken)));

bookingGroup.MapGet("/admin/bookings/{bookingId}", [Authorize(Policy = AuthorizationPolicies.AdminAccess)] async (
    string bookingId,
    GetAdminBookingDetailHandler handler,
    CancellationToken cancellationToken) =>
    ToResult(await handler.HandleAsync(new GetAdminBookingDetailQuery(bookingId), cancellationToken)));

app.MapDefaultEndpoints("booking-api");
app.Run();

static async Task<Result<ProviderBookingProjection>> GetProviderProjectionAsync(HttpRequest request, PartiesBookingProjectionClient projectionClient, CancellationToken cancellationToken)
{
    var authorizationHeader = request.Headers.Authorization.ToString();
    if (string.IsNullOrWhiteSpace(authorizationHeader))
    {
        return Result<ProviderBookingProjection>.Failure(new Error("booking.provider_projection.unauthorized", "An authenticated provider session is required."));
    }

    return await projectionClient.GetCurrentProviderProjectionAsync(authorizationHeader, cancellationToken);
}

static async Task<Result<CustomerBookingActor>> GetCustomerActorAsync(HttpRequest request, PartiesBookingProjectionClient projectionClient, CancellationToken cancellationToken)
{
    var authorizationHeader = request.Headers.Authorization.ToString();
    if (string.IsNullOrWhiteSpace(authorizationHeader))
    {
        return Result<CustomerBookingActor>.Failure(new Error("booking.customer_projection.unauthorized", "An authenticated customer session is required."));
    }

    var profileResult = await projectionClient.GetCurrentUserProfileAsync(authorizationHeader, cancellationToken);
    if (profileResult.IsFailure)
    {
        return Result<CustomerBookingActor>.Failure(profileResult.Error!);
    }

    if (string.IsNullOrWhiteSpace(profileResult.Value!.CustomerProfileId))
    {
        return Result<CustomerBookingActor>.Failure(new Error("booking.customer_projection.missing", "A customer profile is required for this booking action."));
    }

    return Result<CustomerBookingActor>.Success(new CustomerBookingActor(profileResult.Value.UserId, profileResult.Value.CustomerProfileId));
}

static async Task<Result<ProviderAvailabilitySnapshot>> GetProviderAvailabilityAsync(HttpRequest request, PartiesBookingProjectionClient projectionClient, CancellationToken cancellationToken)
{
    var authorizationHeader = request.Headers.Authorization.ToString();
    if (string.IsNullOrWhiteSpace(authorizationHeader))
    {
        return Result<ProviderAvailabilitySnapshot>.Failure(new Error("booking.provider_projection.unauthorized", "An authenticated provider session is required."));
    }

    return await projectionClient.GetCurrentProviderAvailabilityAsync(authorizationHeader, cancellationToken);
}

static IResult ToResult<T>(Result<T> result) => result.IsSuccess ? Results.Ok(result.Value) : Failure(result.Error!);

static IResult Failure(Error error)
{
    var statusCode = error.Code switch
    {
        var code when code.Contains("forbidden", StringComparison.OrdinalIgnoreCase) => StatusCodes.Status403Forbidden,
        var code when code.Contains("unauthorized", StringComparison.OrdinalIgnoreCase) => StatusCodes.Status401Unauthorized,
        var code when code.EndsWith("missing", StringComparison.OrdinalIgnoreCase) => StatusCodes.Status404NotFound,
        var code when code.Contains("conflict", StringComparison.OrdinalIgnoreCase) => StatusCodes.Status409Conflict,
        _ => StatusCodes.Status400BadRequest
    };

    return Results.Json(new { error = new { error.Code, error.Message } }, statusCode: statusCode);
}

public partial class Program;
