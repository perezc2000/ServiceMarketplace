using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using ServiceMarketplace.Contracts.Foundation;
using ServiceMarketplace.Contracts.Marketplace;
using ServiceMarketplace.Identity.Infrastructure;
using ServiceMarketplace.Marketplace.Api.Composition;
using ServiceMarketplace.Marketplace.Application;
using ServiceMarketplace.Marketplace.Application.Abstractions;
using ServiceMarketplace.Marketplace.Application.UseCases;
using ServiceMarketplace.Marketplace.Infrastructure;
using ServiceMarketplace.ServiceDefaults.Authentication;
using ServiceMarketplace.ServiceDefaults.Hosting;
using ServiceMarketplace.SharedKernel.Configuration;
using ServiceMarketplace.SharedKernel.Results;
using ServiceMarketplace.SharedKernel.Security;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceMarketplaceApiDefaults("marketplace-api");
var moduleApiOptions = builder.Services.BindModuleApiOptions(builder.Configuration, "marketplace");
builder.Services.AddOptions<PartiesMarketplaceAccessOptions>()
    .Bind(builder.Configuration.GetSection("Modules:Parties:Api"))
    .Validate(options => !string.IsNullOrWhiteSpace(options.BaseUrl), "Parties API base URL is required.")
    .ValidateOnStart();
builder.Services.AddHttpClient<PartiesMarketplaceProjectionClient>();
builder.Services.AddMarketplaceApplication();
builder.Services.AddIdentityInfrastructure(builder.Configuration);
builder.Services.AddMarketplaceInfrastructure(builder.Configuration);

var app = builder.Build();
app.UseServiceMarketplaceApiDefaults();

var marketplaceGroup = app.MapGroup(moduleApiOptions.BasePath);

marketplaceGroup.MapGet("/foundation", [Authorize(Policy = AuthorizationPolicies.AuthenticatedUser)] (IOptions<SecurityOptions> securityOptions) =>
    Results.Ok(new ModuleFoundationResponse(
        "Marketplace",
        "ready",
        moduleApiOptions.BasePath,
        securityOptions.Value.AuthenticationScheme,
        AuthorizationPolicies.RequiredRoles[AuthorizationPolicies.AuthenticatedUser])));

marketplaceGroup.MapGet("/categories", async (
    ListPublicServiceCategoriesHandler handler,
    CancellationToken cancellationToken) =>
    ToResult(await handler.HandleAsync(cancellationToken))).AllowAnonymous();

marketplaceGroup.MapGet("/admin/categories", [Authorize(Policy = AuthorizationPolicies.AdminAccess)] async (
    ListAdminServiceCategoriesHandler handler,
    CancellationToken cancellationToken) =>
    ToResult(await handler.HandleAsync(cancellationToken)));

marketplaceGroup.MapPost("/admin/categories", [Authorize(Policy = AuthorizationPolicies.AdminAccess)] async (
    UpsertServiceCategoryRequest request,
    CreateServiceCategoryHandler handler,
    CancellationToken cancellationToken) =>
    ToResult(await handler.HandleAsync(new CreateServiceCategoryCommand(request), cancellationToken)));

marketplaceGroup.MapPut("/admin/categories/{categoryId}", [Authorize(Policy = AuthorizationPolicies.AdminAccess)] async (
    string categoryId,
    UpsertServiceCategoryRequest request,
    UpdateServiceCategoryHandler handler,
    CancellationToken cancellationToken) =>
    ToResult(await handler.HandleAsync(new UpdateServiceCategoryCommand(categoryId, request), cancellationToken)));

marketplaceGroup.MapPost("/admin/categories/{categoryId}/activate", [Authorize(Policy = AuthorizationPolicies.AdminAccess)] async (
    string categoryId,
    SetServiceCategoryActivationHandler handler,
    CancellationToken cancellationToken) =>
    ToResult(await handler.HandleAsync(new SetServiceCategoryActivationCommand(categoryId, true), cancellationToken)));

marketplaceGroup.MapPost("/admin/categories/{categoryId}/deactivate", [Authorize(Policy = AuthorizationPolicies.AdminAccess)] async (
    string categoryId,
    SetServiceCategoryActivationHandler handler,
    CancellationToken cancellationToken) =>
    ToResult(await handler.HandleAsync(new SetServiceCategoryActivationCommand(categoryId, false), cancellationToken)));

marketplaceGroup.MapGet("/me/offerings", [Authorize(Policy = AuthorizationPolicies.ProfessionalAccess)] async (
    HttpRequest request,
    PartiesMarketplaceProjectionClient projectionClient,
    ListCurrentProviderOfferingsHandler handler,
    CancellationToken cancellationToken) =>
{
    var projectionResult = await GetProviderProjectionAsync(request, projectionClient, cancellationToken);
    if (projectionResult.IsFailure)
    {
        return Failure(projectionResult.Error!);
    }

    return ToResult(await handler.HandleAsync(new ListCurrentProviderOfferingsQuery(projectionResult.Value!.ProviderProfileId), cancellationToken));
});

marketplaceGroup.MapPost("/me/offerings", [Authorize(Policy = AuthorizationPolicies.ProfessionalAccess)] async (
    UpsertServiceOfferingRequest request,
    HttpRequest httpRequest,
    PartiesMarketplaceProjectionClient projectionClient,
    CreateServiceOfferingHandler handler,
    CancellationToken cancellationToken) =>
{
    var projectionResult = await GetProviderProjectionAsync(httpRequest, projectionClient, cancellationToken);
    if (projectionResult.IsFailure)
    {
        return Failure(projectionResult.Error!);
    }

    return ToResult(await handler.HandleAsync(new CreateServiceOfferingCommand(projectionResult.Value!, request), cancellationToken));
});

marketplaceGroup.MapPut("/me/offerings/{offeringId}", [Authorize(Policy = AuthorizationPolicies.ProfessionalAccess)] async (
    string offeringId,
    UpsertServiceOfferingRequest request,
    HttpRequest httpRequest,
    PartiesMarketplaceProjectionClient projectionClient,
    UpdateServiceOfferingHandler handler,
    CancellationToken cancellationToken) =>
{
    var projectionResult = await GetProviderProjectionAsync(httpRequest, projectionClient, cancellationToken);
    if (projectionResult.IsFailure)
    {
        return Failure(projectionResult.Error!);
    }

    return ToResult(await handler.HandleAsync(new UpdateServiceOfferingCommand(offeringId, projectionResult.Value!, request), cancellationToken));
});

marketplaceGroup.MapPost("/me/offerings/{offeringId}/status", [Authorize(Policy = AuthorizationPolicies.ProfessionalAccess)] async (
    string offeringId,
    ChangeServiceOfferingStatusRequest request,
    HttpRequest httpRequest,
    PartiesMarketplaceProjectionClient projectionClient,
    ChangeServiceOfferingStatusHandler handler,
    CancellationToken cancellationToken) =>
{
    var projectionResult = await GetProviderProjectionAsync(httpRequest, projectionClient, cancellationToken);
    if (projectionResult.IsFailure)
    {
        return Failure(projectionResult.Error!);
    }

    return ToResult(await handler.HandleAsync(new ChangeServiceOfferingStatusCommand(offeringId, projectionResult.Value!, request.Status), cancellationToken));
});

marketplaceGroup.MapGet("/offerings/search", async (
    string? query,
    string? categorySlug,
    string? coverageZoneCode,
    decimal? minimumPrice,
    decimal? maximumPrice,
    int? availabilityDayOfWeek,
    decimal? minimumRating,
    bool? verifiedOnly,
    bool? instantBookOnly,
    string? sortBy,
    int? skip,
    int? take,
    SearchServiceOfferingsHandler handler,
    CancellationToken cancellationToken) =>
    ToResult(await handler.HandleAsync(
        new SearchServiceOfferingsQuery(
            new SearchServiceOfferingsRequest(
                query,
                categorySlug,
                coverageZoneCode,
                minimumPrice,
                maximumPrice,
                availabilityDayOfWeek,
                minimumRating,
                verifiedOnly ?? false,
                instantBookOnly ?? false,
                sortBy,
                skip ?? 0,
                take ?? 12)),
        cancellationToken))).AllowAnonymous();

marketplaceGroup.MapGet("/providers/{publicSlug}", async (
    string publicSlug,
    GetMarketplaceProviderPublicProfileHandler handler,
    CancellationToken cancellationToken) =>
    ToResult(await handler.HandleAsync(new GetMarketplaceProviderPublicProfileQuery(publicSlug), cancellationToken))).AllowAnonymous();

marketplaceGroup.MapGet("/me/quote-requests", [Authorize(Policy = AuthorizationPolicies.CustomerAccess)] async (
    HttpRequest request,
    PartiesMarketplaceProjectionClient projectionClient,
    ListCustomerQuoteRequestsHandler handler,
    CancellationToken cancellationToken) =>
{
    var customerResult = await GetCustomerActorAsync(request, projectionClient, cancellationToken);
    if (customerResult.IsFailure)
    {
        return Failure(customerResult.Error!);
    }

    return ToResult(await handler.HandleAsync(new ListCustomerQuoteRequestsQuery(customerResult.Value!), cancellationToken));
});

marketplaceGroup.MapPost("/me/quote-requests", [Authorize(Policy = AuthorizationPolicies.CustomerAccess)] async (
    CreateQuoteRequestRequest request,
    HttpRequest httpRequest,
    PartiesMarketplaceProjectionClient projectionClient,
    CreateCustomerQuoteRequestHandler handler,
    CancellationToken cancellationToken) =>
{
    var customerResult = await GetCustomerActorAsync(httpRequest, projectionClient, cancellationToken);
    if (customerResult.IsFailure)
    {
        return Failure(customerResult.Error!);
    }

    return ToResult(await handler.HandleAsync(new CreateCustomerQuoteRequestCommand(customerResult.Value!, request), cancellationToken));
});

marketplaceGroup.MapPost("/me/quote-requests/{quoteRequestId}/cancel", [Authorize(Policy = AuthorizationPolicies.CustomerAccess)] async (
    string quoteRequestId,
    HttpRequest httpRequest,
    PartiesMarketplaceProjectionClient projectionClient,
    CancelCustomerQuoteRequestHandler handler,
    CancellationToken cancellationToken) =>
{
    var customerResult = await GetCustomerActorAsync(httpRequest, projectionClient, cancellationToken);
    if (customerResult.IsFailure)
    {
        return Failure(customerResult.Error!);
    }

    return ToResult(await handler.HandleAsync(new CancelCustomerQuoteRequestCommand(quoteRequestId, customerResult.Value!), cancellationToken));
});

marketplaceGroup.MapGet("/me/quote-requests/{quoteRequestId}/comparison", [Authorize(Policy = AuthorizationPolicies.CustomerAccess)] async (
    string quoteRequestId,
    HttpRequest httpRequest,
    PartiesMarketplaceProjectionClient projectionClient,
    GetCustomerQuoteComparisonHandler handler,
    CancellationToken cancellationToken) =>
{
    var customerResult = await GetCustomerActorAsync(httpRequest, projectionClient, cancellationToken);
    if (customerResult.IsFailure)
    {
        return Failure(customerResult.Error!);
    }

    return ToResult(await handler.HandleAsync(new GetCustomerQuoteComparisonQuery(quoteRequestId, customerResult.Value!), cancellationToken));
});

marketplaceGroup.MapPost("/me/quote-requests/{quoteRequestId}/accept", [Authorize(Policy = AuthorizationPolicies.CustomerAccess)] async (
    string quoteRequestId,
    AcceptQuoteRequest request,
    HttpRequest httpRequest,
    PartiesMarketplaceProjectionClient projectionClient,
    AcceptCustomerQuoteHandler handler,
    CancellationToken cancellationToken) =>
{
    var customerResult = await GetCustomerActorAsync(httpRequest, projectionClient, cancellationToken);
    if (customerResult.IsFailure)
    {
        return Failure(customerResult.Error!);
    }

    return ToResult(await handler.HandleAsync(new AcceptCustomerQuoteCommand(quoteRequestId, customerResult.Value!, request), cancellationToken));
});

marketplaceGroup.MapGet("/me/quote-inbox", [Authorize(Policy = AuthorizationPolicies.ProfessionalAccess)] async (
    HttpRequest httpRequest,
    PartiesMarketplaceProjectionClient projectionClient,
    ListProviderQuoteInboxHandler handler,
    CancellationToken cancellationToken) =>
{
    var projectionResult = await GetProviderProjectionAsync(httpRequest, projectionClient, cancellationToken);
    if (projectionResult.IsFailure)
    {
        return Failure(projectionResult.Error!);
    }

    return ToResult(await handler.HandleAsync(new ListProviderQuoteInboxQuery(projectionResult.Value!), cancellationToken));
});

marketplaceGroup.MapPost("/me/quote-inbox/{quoteRequestId}/quotes", [Authorize(Policy = AuthorizationPolicies.ProfessionalAccess)] async (
    string quoteRequestId,
    SubmitProviderQuoteRequest request,
    HttpRequest httpRequest,
    PartiesMarketplaceProjectionClient projectionClient,
    SubmitProviderQuoteHandler handler,
    CancellationToken cancellationToken) =>
{
    var projectionResult = await GetProviderProjectionAsync(httpRequest, projectionClient, cancellationToken);
    if (projectionResult.IsFailure)
    {
        return Failure(projectionResult.Error!);
    }

    return ToResult(await handler.HandleAsync(new SubmitProviderQuoteCommand(quoteRequestId, projectionResult.Value!, request), cancellationToken));
});

app.MapDefaultEndpoints("marketplace-api");
app.Run();

static async Task<Result<ProviderDiscoveryProjection>> GetProviderProjectionAsync(
    HttpRequest request,
    PartiesMarketplaceProjectionClient projectionClient,
    CancellationToken cancellationToken)
{
    var authorizationHeader = request.Headers.Authorization.ToString();
    if (string.IsNullOrWhiteSpace(authorizationHeader))
    {
        return Result<ProviderDiscoveryProjection>.Failure(new Error("marketplace.provider_projection.unauthorized", "An authenticated provider session is required."));
    }

    return await projectionClient.GetCurrentProviderProjectionAsync(authorizationHeader, cancellationToken);
}

static async Task<Result<CustomerMarketplaceActor>> GetCustomerActorAsync(
    HttpRequest request,
    PartiesMarketplaceProjectionClient projectionClient,
    CancellationToken cancellationToken)
{
    var authorizationHeader = request.Headers.Authorization.ToString();
    if (string.IsNullOrWhiteSpace(authorizationHeader))
    {
        return Result<CustomerMarketplaceActor>.Failure(new Error("marketplace.customer_projection.unauthorized", "An authenticated customer session is required."));
    }

    var profileResult = await projectionClient.GetCurrentUserProfileAsync(authorizationHeader, cancellationToken);
    if (profileResult.IsFailure)
    {
        return Result<CustomerMarketplaceActor>.Failure(profileResult.Error!);
    }

    if (string.IsNullOrWhiteSpace(profileResult.Value!.CustomerProfileId))
    {
        return Result<CustomerMarketplaceActor>.Failure(new Error("marketplace.customer_projection.missing", "A customer profile is required for this quote action."));
    }

    return Result<CustomerMarketplaceActor>.Success(new CustomerMarketplaceActor(profileResult.Value.UserId, profileResult.Value.CustomerProfileId));
}

static IResult ToResult<T>(Result<T> result)
    => result.IsSuccess ? Results.Ok(result.Value) : Failure(result.Error!);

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
