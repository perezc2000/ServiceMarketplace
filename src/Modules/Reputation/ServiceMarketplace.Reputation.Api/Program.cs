using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using ServiceMarketplace.Contracts.Foundation;
using ServiceMarketplace.Contracts.Reputation;
using ServiceMarketplace.Identity.Infrastructure;
using ServiceMarketplace.Reputation.Api.Composition;
using ServiceMarketplace.Reputation.Application;
using ServiceMarketplace.Reputation.Application.Abstractions;
using ServiceMarketplace.Reputation.Application.UseCases;
using ServiceMarketplace.Reputation.Infrastructure;
using ServiceMarketplace.ServiceDefaults.Authentication;
using ServiceMarketplace.ServiceDefaults.Hosting;
using ServiceMarketplace.SharedKernel.Configuration;
using ServiceMarketplace.SharedKernel.Results;
using ServiceMarketplace.SharedKernel.Security;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceMarketplaceApiDefaults("reputation-api");
var moduleApiOptions = builder.Services.BindModuleApiOptions(builder.Configuration, "reputation");
builder.Services.AddOptions<BookingReviewAccessOptions>()
    .Bind(builder.Configuration.GetSection("Modules:Booking:Api"))
    .Validate(options => !string.IsNullOrWhiteSpace(options.BaseUrl), "Booking API base URL is required.")
    .ValidateOnStart();
builder.Services.AddHttpClient<BookingReviewEligibilityClient>();
builder.Services.AddScoped<IBookingReviewEligibilityGateway, BookingReviewEligibilityGateway>();
builder.Services.AddReputationApplication();
builder.Services.AddIdentityInfrastructure(builder.Configuration);
builder.Services.AddReputationInfrastructure(builder.Configuration);

var app = builder.Build();
app.UseServiceMarketplaceApiDefaults();

var reputationGroup = app.MapGroup(moduleApiOptions.BasePath);

reputationGroup.MapGet("/foundation", [Authorize(Policy = AuthorizationPolicies.AuthenticatedUser)] (IOptions<SecurityOptions> securityOptions) =>
    Results.Ok(new ModuleFoundationResponse(
        "Reputation",
        "ready",
        moduleApiOptions.BasePath,
        securityOptions.Value.AuthenticationScheme,
        AuthorizationPolicies.RequiredRoles[AuthorizationPolicies.AuthenticatedUser])));

reputationGroup.MapGet("/me/bookings/{bookingId}/review", [Authorize(Policy = AuthorizationPolicies.CustomerAccess)] async (
    string bookingId,
    HttpRequest request,
    GetCustomerBookingReviewContextHandler handler,
    CancellationToken cancellationToken) =>
{
    var authorization = request.Headers.Authorization.ToString();
    return ToResult(await handler.HandleAsync(new GetCustomerBookingReviewContextQuery(bookingId, authorization), cancellationToken));
});

reputationGroup.MapPost("/me/bookings/{bookingId}/review", [Authorize(Policy = AuthorizationPolicies.CustomerAccess)] async (
    string bookingId,
    CreateReviewRequest request,
    HttpRequest httpRequest,
    SubmitCustomerBookingReviewHandler handler,
    CancellationToken cancellationToken) =>
{
    var authorization = httpRequest.Headers.Authorization.ToString();
    return ToResult(await handler.HandleAsync(new SubmitCustomerBookingReviewCommand(bookingId, authorization, request), cancellationToken));
});

reputationGroup.MapGet("/providers/{providerId}/summary", async (
    string providerId,
    GetProviderReputationSummaryHandler handler,
    CancellationToken cancellationToken) =>
    ToResult(await handler.HandleAsync(new GetProviderReputationSummaryQuery(providerId), cancellationToken)));

reputationGroup.MapPost("/providers/summaries/query", async (
    QueryProviderReputationSummariesRequest request,
    QueryProviderReputationSummariesHandler handler,
    CancellationToken cancellationToken) =>
    ToResult(await handler.HandleAsync(new QueryProviderReputationSummariesCommand(request.ProviderIds), cancellationToken)));

reputationGroup.MapPost("/providers/filter-by-rating", async (
    FilterProvidersByMinimumRatingRequest request,
    FilterProvidersByMinimumRatingHandler handler,
    CancellationToken cancellationToken) =>
    ToResult(await handler.HandleAsync(new FilterProvidersByMinimumRatingCommand(request.ProviderIds, request.MinimumRating), cancellationToken)));

reputationGroup.MapGet("/providers/{providerId}/reviews", async (
    string providerId,
    int? take,
    ListProviderPublicReviewsHandler handler,
    CancellationToken cancellationToken) =>
    ToResult(await handler.HandleAsync(new ListProviderPublicReviewsQuery(providerId, Math.Clamp(take ?? 3, 1, 10)), cancellationToken)));

app.Run();

static IResult ToResult<T>(Result<T> result)
    => result.IsSuccess ? Results.Ok(result.Value) : Failure(result.Error!);

static IResult Failure(Error error)
    => Results.Json(new { error = new { code = error.Code, message = error.Message } }, statusCode: MapStatusCode(error.Code));

static int MapStatusCode(string code)
    => code switch
    {
        var value when value.Contains("missing", StringComparison.OrdinalIgnoreCase) => StatusCodes.Status404NotFound,
        var value when value.Contains("forbidden", StringComparison.OrdinalIgnoreCase) => StatusCodes.Status403Forbidden,
        var value when value.Contains("unauthorized", StringComparison.OrdinalIgnoreCase) => StatusCodes.Status401Unauthorized,
        var value when value.Contains("conflict", StringComparison.OrdinalIgnoreCase) => StatusCodes.Status409Conflict,
        _ => StatusCodes.Status400BadRequest
    };
