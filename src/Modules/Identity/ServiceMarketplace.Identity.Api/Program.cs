using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using ServiceMarketplace.Contracts.Foundation;
using ServiceMarketplace.Contracts.Identity;
using ServiceMarketplace.Contracts.Security;
using ServiceMarketplace.Identity.Application;
using ServiceMarketplace.Identity.Application.Configuration;
using ServiceMarketplace.Identity.Application.UseCases;
using ServiceMarketplace.Identity.Infrastructure;
using ServiceMarketplace.ServiceDefaults;
using ServiceMarketplace.ServiceDefaults.Authentication;
using ServiceMarketplace.ServiceDefaults.Hosting;
using ServiceMarketplace.SharedKernel.Configuration;
using ServiceMarketplace.SharedKernel.Results;
using ServiceMarketplace.SharedKernel.Security;

var builder = WebApplication.CreateBuilder(args);

//builder.AddServiceDefaults();

builder.AddServiceMarketplaceApiDefaults("identity-api");
var moduleApiOptions = builder.Services.BindModuleApiOptions(builder.Configuration, "identity");
builder.Services.AddOptions<IdentityAccessOptions>()
    .Bind(builder.Configuration.GetSection("Modules:Identity:Access"))
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddIdentityApplication();
builder.Services.AddIdentityInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseServiceMarketplaceApiDefaults();

var identityGroup = app.MapGroup(moduleApiOptions.BasePath);

identityGroup.MapGet("/foundation", [Authorize(Policy = AuthorizationPolicies.AdminAccess)] (IOptions<SecurityOptions> securityOptions) =>
    Results.Ok(new ModuleFoundationResponse(
        "Identity",
        "ready",
        moduleApiOptions.BasePath,
        securityOptions.Value.AuthenticationScheme,
        AuthorizationPolicies.RequiredRoles[AuthorizationPolicies.AdminAccess])));

identityGroup.MapPost("/login", async (
    LoginRequest request,
    LoginHandler loginHandler,
    CancellationToken cancellationToken) =>
{
    var loginResult = await loginHandler.HandleAsync(new LoginCommand(request.Email, request.Password), cancellationToken);
    return loginResult.IsFailure ? Failure(loginResult.Error!) : Results.Ok(MapAccessSessionResponse(loginResult.Value!));
}).AllowAnonymous();

identityGroup.MapPost("/refresh", async (
    RefreshSessionRequest request,
    RefreshSessionHandler refreshSessionHandler,
    CancellationToken cancellationToken) =>
{
    var refreshResult = await refreshSessionHandler.HandleAsync(new RefreshSessionCommand(request.RefreshToken), cancellationToken);
    return refreshResult.IsFailure ? Failure(refreshResult.Error!) : Results.Ok(MapAccessSessionResponse(refreshResult.Value!));
}).AllowAnonymous();

identityGroup.MapPost("/logout", async (
    LogoutRequest request,
    LogoutSessionHandler logoutSessionHandler,
    CancellationToken cancellationToken) =>
{
    var logoutResult = await logoutSessionHandler.HandleAsync(new LogoutSessionCommand(request.RefreshToken), cancellationToken);
    return logoutResult.IsFailure ? Failure(logoutResult.Error!) : Results.NoContent();
}).AllowAnonymous();

identityGroup.MapPost("/password-reset/request", async (
    RequestPasswordResetRequest request,
    RequestPasswordResetHandler requestPasswordResetHandler,
    CancellationToken cancellationToken) =>
{
    var result = await requestPasswordResetHandler.HandleAsync(new RequestPasswordResetCommand(request.Email), cancellationToken);
    return result.IsFailure
        ? Failure(result.Error!)
        : Results.Ok(new PasswordResetChallengeResponse(true, result.Value!.Token, result.Value.ExpiresUtc));
}).AllowAnonymous();

identityGroup.MapPost("/password-reset/confirm", async (
    ConfirmPasswordResetRequest request,
    ConfirmPasswordResetHandler confirmPasswordResetHandler,
    CancellationToken cancellationToken) =>
{
    var result = await confirmPasswordResetHandler.HandleAsync(new ConfirmPasswordResetCommand(request.Token, request.NewPassword), cancellationToken);
    return result.IsFailure ? Failure(result.Error!) : Results.NoContent();
}).AllowAnonymous();

identityGroup.MapPost("/email-verification/request", [Authorize(Policy = AuthorizationPolicies.AuthenticatedUser)] async (
    RequestEmailVerificationRequest request,
    RequestEmailVerificationHandler requestEmailVerificationHandler,
    ICurrentUserAccessor currentUserAccessor,
    CancellationToken cancellationToken) =>
{
    var currentUser = currentUserAccessor.GetCurrentUser();
    if (!currentUser.IsAuthenticated || string.IsNullOrWhiteSpace(currentUser.UserId))
    {
        return Failure(new Error("identity.email_verification.unauthenticated", "An authenticated user is required."));
    }

    var requestedUserId = string.IsNullOrWhiteSpace(request.UserId) ? currentUser.UserId : request.UserId;
    var isAdmin = currentUser.IsInRole(SystemRoles.PlatformAdmin) || currentUser.IsInRole(SystemRoles.SupportAgent) || currentUser.IsInRole(SystemRoles.FinanceOperator);
    if (!isAdmin && !string.Equals(requestedUserId, currentUser.UserId, StringComparison.OrdinalIgnoreCase))
    {
        return Results.Forbid();
    }

    var result = await requestEmailVerificationHandler.HandleAsync(new RequestEmailVerificationCommand(requestedUserId), cancellationToken);
    return result.IsFailure
        ? Failure(result.Error!)
        : Results.Ok(new EmailVerificationChallengeResponse(true, result.Value!.Token, result.Value.ExpiresUtc));
});

identityGroup.MapPost("/email-verification/confirm", async (
    ConfirmEmailVerificationRequest request,
    ConfirmEmailVerificationHandler confirmEmailVerificationHandler,
    CancellationToken cancellationToken) =>
{
    var result = await confirmEmailVerificationHandler.HandleAsync(new ConfirmEmailVerificationCommand(request.Token), cancellationToken);
    return result.IsFailure ? Failure(result.Error!) : Results.NoContent();
}).AllowAnonymous();

identityGroup.MapGet("/me", [Authorize(Policy = AuthorizationPolicies.AuthenticatedUser)] async (
    HttpRequest request,
    GetCurrentAccessHandler getCurrentAccessHandler,
    CancellationToken cancellationToken) =>
{
    var accessToken = TryGetBearerToken(request);
    if (string.IsNullOrWhiteSpace(accessToken))
    {
        return Results.Unauthorized();
    }

    var accessResult = await getCurrentAccessHandler.HandleAsync(new GetCurrentAccessQuery(accessToken), cancellationToken);
    return accessResult.IsFailure ? Failure(accessResult.Error!) : Results.Ok(MapAccessSessionResponse(accessResult.Value!));
});

identityGroup.MapPost("/roles/assign", [Authorize(Policy = AuthorizationPolicies.AdminAccess)] async (
    AssignRolesRequest request,
    AssignRolesHandler assignRolesHandler,
    CancellationToken cancellationToken) =>
{
    var assignResult = await assignRolesHandler.HandleAsync(new AssignRolesCommand(request.UserId, request.Roles), cancellationToken);
    return assignResult.IsFailure ? Failure(assignResult.Error!) : Results.Ok(MapProvisionedAccessResponse(assignResult.Value!));
});

app.MapDefaultEndpoints("identity-api");

app.Run();

static string? TryGetBearerToken(HttpRequest request)
{
    var header = request.Headers.Authorization.ToString();
    return header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
        ? header["Bearer ".Length..].Trim()
        : null;
}

static AccessUserResponse MapProvisionedAccessResponse(ProvisionAccessAccountResult access)
    => new(access.UserId, access.Email, access.Roles, access.Permissions, access.EmailVerified);

static AccessSessionResponse MapAccessSessionResponse(SessionAuthenticationResult access)
    => new(
        new AccessUserResponse(access.UserId, access.Email, access.Roles, access.Permissions, access.EmailVerified),
        access.AccessToken,
        access.RefreshToken,
        access.AccessTokenExpiresUtc,
        access.RefreshTokenExpiresUtc);

static IResult Failure(Error error)
{
    var statusCode = error.Code switch
    {
        var code when code.Contains("invalid", StringComparison.OrdinalIgnoreCase) && code.StartsWith("identity.login", StringComparison.OrdinalIgnoreCase) => StatusCodes.Status401Unauthorized,
        var code when code.StartsWith("identity.refresh", StringComparison.OrdinalIgnoreCase) => StatusCodes.Status401Unauthorized,
        var code when code.StartsWith("identity.current", StringComparison.OrdinalIgnoreCase) => StatusCodes.Status401Unauthorized,
        var code when code.EndsWith("unauthenticated", StringComparison.OrdinalIgnoreCase) => StatusCodes.Status401Unauthorized,
        var code when code.EndsWith("missing", StringComparison.OrdinalIgnoreCase) => StatusCodes.Status404NotFound,
        _ => StatusCodes.Status400BadRequest
    };

    return Results.Json(new
    {
        error = new
        {
            error.Code,
            error.Message
        }
    }, statusCode: statusCode);
}

public partial class Program;
