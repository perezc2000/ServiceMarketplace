using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using ServiceMarketplace.Contracts.Foundation;
using ServiceMarketplace.Contracts.Identity;
using ServiceMarketplace.Contracts.Parties;
using ServiceMarketplace.Identity.Application;
using ServiceMarketplace.Identity.Application.Configuration;
using ServiceMarketplace.Identity.Application.UseCases;
using ServiceMarketplace.Identity.Infrastructure;
using ServiceMarketplace.Parties.Api.Composition;
using ServiceMarketplace.Parties.Application;
using ServiceMarketplace.Parties.Application.UseCases;
using ServiceMarketplace.Parties.Infrastructure;
using ServiceMarketplace.ServiceDefaults.Authentication;
using ServiceMarketplace.ServiceDefaults.Hosting;
using ServiceMarketplace.SharedKernel.Configuration;
using ServiceMarketplace.SharedKernel.Results;
using ServiceMarketplace.SharedKernel.Security;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceMarketplaceApiDefaults("parties-api");
var moduleApiOptions = builder.Services.BindModuleApiOptions(builder.Configuration, "parties");
builder.Services.AddOptions<IdentityAccessOptions>()
    .Bind(builder.Configuration.GetSection("Modules:Identity:Access"))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddIdentityApplication();
builder.Services.AddIdentityInfrastructure(builder.Configuration);
builder.Services.AddPartiesApplication();
builder.Services.AddPartiesInfrastructure(builder.Configuration);
builder.Services.AddScoped<PartyAccessOrchestrator>();
builder.Services.AddHostedService<SystemAccountBootstrapHostedService>();

var app = builder.Build();
app.UseServiceMarketplaceApiDefaults();

var partiesGroup = app.MapGroup(moduleApiOptions.BasePath);

partiesGroup.MapGet("/foundation", [Authorize(Policy = AuthorizationPolicies.AdminAccess)] (IOptions<SecurityOptions> securityOptions) =>
    Results.Ok(new ModuleFoundationResponse(
        "Parties",
        "ready",
        moduleApiOptions.BasePath,
        securityOptions.Value.AuthenticationScheme,
        AuthorizationPolicies.RequiredRoles[AuthorizationPolicies.AdminAccess])));

partiesGroup.MapPost("/register/customer", async (RegisterCustomerRequest request, PartyAccessOrchestrator orchestrator, CancellationToken cancellationToken) =>
    ToApiOperationResult(await orchestrator.RegisterCustomerAsync(request, cancellationToken))).AllowAnonymous();

partiesGroup.MapPost("/register/provider", async (RegisterProviderRequest request, PartyAccessOrchestrator orchestrator, CancellationToken cancellationToken) =>
    ToApiOperationResult(await orchestrator.RegisterProviderAsync(request, cancellationToken))).AllowAnonymous();

partiesGroup.MapPost("/bootstrap/admin", async (BootstrapAdminRequest request, PartyAccessOrchestrator orchestrator, CancellationToken cancellationToken) =>
    ToApiOperationResult(await orchestrator.BootstrapAdminAsync(request, cancellationToken))).AllowAnonymous();

partiesGroup.MapGet("/me", [Authorize(Policy = AuthorizationPolicies.AuthenticatedUser)] async (
    HttpRequest request,
    GetCurrentAccessHandler getCurrentAccessHandler,
    GetCurrentUserPartyProfileHandler getCurrentUserPartyProfileHandler,
    CancellationToken cancellationToken) =>
{
    var accessToken = TryGetBearerToken(request);
    if (string.IsNullOrWhiteSpace(accessToken))
    {
        return Results.Unauthorized();
    }

    var accessResult = await getCurrentAccessHandler.HandleAsync(new GetCurrentAccessQuery(accessToken), cancellationToken);
    if (accessResult.IsFailure)
    {
        return Failure(accessResult.Error!);
    }

    var partyResult = await getCurrentUserPartyProfileHandler.HandleAsync(cancellationToken);
    if (partyResult.IsFailure)
    {
        return Failure(partyResult.Error!);
    }

    return Results.Ok(MapCurrentUserProfileResponse(partyResult.Value!, accessResult.Value!));
});

partiesGroup.MapPut("/me/customer-profile", [Authorize(Policy = AuthorizationPolicies.CustomerAccess)] async (
    UpdateCustomerProfileRequest request,
    HttpRequest httpRequest,
    ICurrentUserAccessor currentUserAccessor,
    GetCurrentAccessHandler getCurrentAccessHandler,
    UpdateCustomerProfileHandler updateCustomerProfileHandler,
    GetCurrentUserPartyProfileHandler getCurrentUserPartyProfileHandler,
    CancellationToken cancellationToken) =>
{
    var currentUser = currentUserAccessor.GetCurrentUser();
    if (!currentUser.IsAuthenticated || string.IsNullOrWhiteSpace(currentUser.UserId))
    {
        return Results.Unauthorized();
    }

    var updateResult = await updateCustomerProfileHandler.HandleAsync(new UpdateCustomerProfileCommand(currentUser.UserId, request), cancellationToken);
    if (updateResult.IsFailure)
    {
        return Failure(updateResult.Error!);
    }

    var accessToken = TryGetBearerToken(httpRequest);
    if (string.IsNullOrWhiteSpace(accessToken))
    {
        return Results.Unauthorized();
    }

    var accessResult = await getCurrentAccessHandler.HandleAsync(new GetCurrentAccessQuery(accessToken), cancellationToken);
    if (accessResult.IsFailure)
    {
        return Failure(accessResult.Error!);
    }

    var partyResult = await getCurrentUserPartyProfileHandler.HandleAsync(cancellationToken);
    if (partyResult.IsFailure)
    {
        return Failure(partyResult.Error!);
    }

    return Results.Ok(MapCurrentUserProfileResponse(partyResult.Value!, accessResult.Value!));
});

partiesGroup.MapPut("/me/provider-profile", [Authorize(Policy = AuthorizationPolicies.ProfessionalAccess)] async (
    UpdateProviderProfileRequest request,
    HttpRequest httpRequest,
    ICurrentUserAccessor currentUserAccessor,
    GetCurrentAccessHandler getCurrentAccessHandler,
    UpdateProviderProfileHandler updateProviderProfileHandler,
    GetCurrentUserPartyProfileHandler getCurrentUserPartyProfileHandler,
    CancellationToken cancellationToken) =>
{
    var currentUser = currentUserAccessor.GetCurrentUser();
    if (!currentUser.IsAuthenticated || string.IsNullOrWhiteSpace(currentUser.UserId))
    {
        return Results.Unauthorized();
    }

    var updateResult = await updateProviderProfileHandler.HandleAsync(new UpdateProviderProfileCommand(currentUser.UserId, request), cancellationToken);
    if (updateResult.IsFailure)
    {
        return Failure(updateResult.Error!);
    }

    var accessToken = TryGetBearerToken(httpRequest);
    if (string.IsNullOrWhiteSpace(accessToken))
    {
        return Results.Unauthorized();
    }

    var accessResult = await getCurrentAccessHandler.HandleAsync(new GetCurrentAccessQuery(accessToken), cancellationToken);
    if (accessResult.IsFailure)
    {
        return Failure(accessResult.Error!);
    }

    var partyResult = await getCurrentUserPartyProfileHandler.HandleAsync(cancellationToken);
    if (partyResult.IsFailure)
    {
        return Failure(partyResult.Error!);
    }

    return Results.Ok(MapCurrentUserProfileResponse(partyResult.Value!, accessResult.Value!));
});

partiesGroup.MapGet("/me/provider-onboarding", [Authorize(Policy = AuthorizationPolicies.ProfessionalAccess)] async (
    GetCurrentProviderOnboardingHandler handler,
    CancellationToken cancellationToken) =>
    ToResult(await handler.HandleAsync(cancellationToken)));

partiesGroup.MapPut("/me/provider-onboarding", [Authorize(Policy = AuthorizationPolicies.ProfessionalAccess)] async (
    UpdateProviderProfileRequest request,
    ICurrentUserAccessor currentUserAccessor,
    UpdateProviderProfileHandler updateProviderProfileHandler,
    GetCurrentProviderOnboardingHandler getCurrentProviderOnboardingHandler,
    CancellationToken cancellationToken) =>
{
    var currentUser = currentUserAccessor.GetCurrentUser();
    if (!currentUser.IsAuthenticated || string.IsNullOrWhiteSpace(currentUser.UserId))
    {
        return Results.Unauthorized();
    }

    var updateResult = await updateProviderProfileHandler.HandleAsync(new UpdateProviderProfileCommand(currentUser.UserId, request), cancellationToken);
    if (updateResult.IsFailure)
    {
        return Failure(updateResult.Error!);
    }

    return ToResult(await getCurrentProviderOnboardingHandler.HandleAsync(cancellationToken));
});

partiesGroup.MapPost("/me/provider-onboarding/documents", [Authorize(Policy = AuthorizationPolicies.ProfessionalAccess)] async (
    UploadProviderDocumentRequest request,
    ICurrentUserAccessor currentUserAccessor,
    SubmitProviderDocumentHandler submitProviderDocumentHandler,
    CancellationToken cancellationToken) =>
{
    var currentUser = currentUserAccessor.GetCurrentUser();
    if (!currentUser.IsAuthenticated || string.IsNullOrWhiteSpace(currentUser.UserId))
    {
        return Results.Unauthorized();
    }

    return ToResult(await submitProviderDocumentHandler.HandleAsync(new SubmitProviderDocumentCommand(currentUser.UserId, request), cancellationToken));
});

partiesGroup.MapPost("/me/provider-onboarding/submit", [Authorize(Policy = AuthorizationPolicies.ProfessionalAccess)] async (
    SubmitProviderOnboardingRequest request,
    ICurrentUserAccessor currentUserAccessor,
    SubmitProviderForReviewHandler submitProviderForReviewHandler,
    CancellationToken cancellationToken) =>
{
    var currentUser = currentUserAccessor.GetCurrentUser();
    if (!currentUser.IsAuthenticated || string.IsNullOrWhiteSpace(currentUser.UserId))
    {
        return Results.Unauthorized();
    }

    return ToResult(await submitProviderForReviewHandler.HandleAsync(new SubmitProviderForReviewCommand(currentUser.UserId, request), cancellationToken));
});

partiesGroup.MapGet("/admin/provider-reviews", [Authorize(Policy = AuthorizationPolicies.AdminAccess)] async (
    ListPendingProviderReviewsHandler handler,
    CancellationToken cancellationToken) =>
    ToResult(await handler.HandleAsync(cancellationToken)));

partiesGroup.MapGet("/admin/provider-reviews/{providerProfileId}", [Authorize(Policy = AuthorizationPolicies.AdminAccess)] async (
    string providerProfileId,
    GetProviderReviewSubmissionHandler handler,
    CancellationToken cancellationToken) =>
    ToResult(await handler.HandleAsync(new GetProviderReviewSubmissionQuery(providerProfileId), cancellationToken)));

partiesGroup.MapPost("/admin/provider-reviews/{providerProfileId}", [Authorize(Policy = AuthorizationPolicies.AdminAccess)] async (
    string providerProfileId,
    ReviewProviderVerificationRequest request,
    ICurrentUserAccessor currentUserAccessor,
    ReviewProviderVerificationHandler handler,
    CancellationToken cancellationToken) =>
{
    var currentUser = currentUserAccessor.GetCurrentUser();
    if (!currentUser.IsAuthenticated || string.IsNullOrWhiteSpace(currentUser.UserId))
    {
        return Results.Unauthorized();
    }

    return ToResult(await handler.HandleAsync(new ReviewProviderVerificationCommand(providerProfileId, currentUser.UserId, request), cancellationToken));
});

partiesGroup.MapGet("/providers/{publicSlug}", async (
    string publicSlug,
    GetProviderPublicProfileHandler handler,
    CancellationToken cancellationToken) =>
    ToResult(await handler.HandleAsync(new GetProviderPublicProfileQuery(publicSlug), cancellationToken))).AllowAnonymous();

app.MapDefaultEndpoints("parties-api");
app.Run();

static string? TryGetBearerToken(HttpRequest request)
{
    var header = request.Headers.Authorization.ToString();
    return header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
        ? header["Bearer ".Length..].Trim()
        : null;
}

static CurrentUserProfileResponse MapCurrentUserProfileResponse(PartyProfileSnapshot party, SessionAuthenticationResult access)
    => new(
        party.UserId,
        access.Email,
        party.DisplayName,
        party.CustomerProfileId,
        party.ProviderProfileId,
        access.Roles,
        access.Permissions,
        access.EmailVerified,
        party.PublicSlug,
        party.PublicDisplayName,
        party.IsProviderVisible);

static IResult ToResult<T>(Result<T> result)
    => result.IsSuccess ? Results.Ok(result.Value) : Failure(result.Error!);

static IResult ToApiOperationResult<T>(ApiOperationResult<T> result)
    => result.IsSuccess ? Results.Json(result.Value, statusCode: result.StatusCode) : Failure(result.Error!, result.StatusCode);

static IResult Failure(Error error, int? forcedStatusCode = null)
{
    var statusCode = forcedStatusCode ?? error.Code switch
    {
        var code when code.EndsWith("secret_invalid", StringComparison.OrdinalIgnoreCase) => StatusCodes.Status403Forbidden,
        var code when code.EndsWith("missing", StringComparison.OrdinalIgnoreCase) => StatusCodes.Status404NotFound,
        var code when code.EndsWith("in_use", StringComparison.OrdinalIgnoreCase) => StatusCodes.Status409Conflict,
        var code when code.Contains("conflict", StringComparison.OrdinalIgnoreCase) => StatusCodes.Status409Conflict,
        var code when code.EndsWith("in_progress", StringComparison.OrdinalIgnoreCase) => StatusCodes.Status409Conflict,
        var code when code.EndsWith("execution_failed", StringComparison.OrdinalIgnoreCase) => StatusCodes.Status500InternalServerError,
        var code when code.EndsWith("cache_invalid", StringComparison.OrdinalIgnoreCase) => StatusCodes.Status500InternalServerError,
        _ => StatusCodes.Status400BadRequest
    };

    return Results.Json(new { error = new { error.Code, error.Message } }, statusCode: statusCode);
}

public partial class Program;
