using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using ServiceMarketplace.Messaging.Application;
using ServiceMarketplace.Messaging.Application.UseCases;
using ServiceMarketplace.Identity.Infrastructure;
using ServiceMarketplace.Messaging.Infrastructure;
using ServiceMarketplace.Contracts.Foundation;
using ServiceMarketplace.Contracts.Messaging;
using ServiceMarketplace.ServiceDefaults.Authentication;
using ServiceMarketplace.ServiceDefaults.Hosting;
using ServiceMarketplace.SharedKernel.Configuration;
using ServiceMarketplace.SharedKernel.Results;
using ServiceMarketplace.SharedKernel.Security;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceMarketplaceApiDefaults("messaging-api");
var moduleApiOptions = builder.Services.BindModuleApiOptions(builder.Configuration, "messaging");
builder.Services.AddMessagingApplication();
builder.Services.AddIdentityInfrastructure(builder.Configuration);
builder.Services.AddMessagingInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseServiceMarketplaceApiDefaults();
var messagingGroup = app.MapGroup(moduleApiOptions.BasePath);

messagingGroup.MapGet("/foundation", [Authorize(Policy = AuthorizationPolicies.AuthenticatedUser)] (IOptions<SecurityOptions> securityOptions) =>
    Results.Ok(new ModuleFoundationResponse(
        "Messaging",
        "ready",
        moduleApiOptions.BasePath,
        securityOptions.Value.AuthenticationScheme,
        AuthorizationPolicies.RequiredRoles[AuthorizationPolicies.AuthenticatedUser])));

messagingGroup.MapPost("/conversations/ensure", [Authorize(Policy = AuthorizationPolicies.AuthenticatedUser)] async (
    EnsureConversationThreadRequest request,
    ICurrentUserAccessor currentUserAccessor,
    EnsureConversationThreadHandler handler,
    CancellationToken cancellationToken) =>
{
    var currentUser = currentUserAccessor.GetCurrentUser();
    if (!currentUser.IsAuthenticated || string.IsNullOrWhiteSpace(currentUser.UserId))
    {
        return Results.Unauthorized();
    }

    return ToResult(await handler.HandleAsync(new EnsureConversationThreadCommand(currentUser.UserId, request), cancellationToken));
});

messagingGroup.MapGet("/conversations/by-context", [Authorize(Policy = AuthorizationPolicies.AuthenticatedUser)] async (
    string relatedEntityType,
    string relatedEntityId,
    ICurrentUserAccessor currentUserAccessor,
    GetConversationThreadByContextHandler handler,
    CancellationToken cancellationToken) =>
{
    var currentUser = currentUserAccessor.GetCurrentUser();
    if (!currentUser.IsAuthenticated || string.IsNullOrWhiteSpace(currentUser.UserId))
    {
        return Results.Unauthorized();
    }

    return ToResult(await handler.HandleAsync(new GetConversationThreadByContextQuery(currentUser.UserId, relatedEntityType, relatedEntityId), cancellationToken));
});

messagingGroup.MapGet("/conversations/{threadId}/messages", [Authorize(Policy = AuthorizationPolicies.AuthenticatedUser)] async (
    string threadId,
    int? take,
    ICurrentUserAccessor currentUserAccessor,
    ListConversationMessagesHandler handler,
    CancellationToken cancellationToken) =>
{
    var currentUser = currentUserAccessor.GetCurrentUser();
    if (!currentUser.IsAuthenticated || string.IsNullOrWhiteSpace(currentUser.UserId))
    {
        return Results.Unauthorized();
    }

    return ToResult(await handler.HandleAsync(new ListConversationMessagesQuery(currentUser.UserId, threadId, take ?? 50), cancellationToken));
});

messagingGroup.MapPost("/conversations/{threadId}/messages", [Authorize(Policy = AuthorizationPolicies.AuthenticatedUser)] async (
    string threadId,
    SendConversationMessageRequest request,
    ICurrentUserAccessor currentUserAccessor,
    SendConversationMessageHandler handler,
    CancellationToken cancellationToken) =>
{
    var currentUser = currentUserAccessor.GetCurrentUser();
    if (!currentUser.IsAuthenticated || string.IsNullOrWhiteSpace(currentUser.UserId))
    {
        return Results.Unauthorized();
    }

    return ToResult(await handler.HandleAsync(new SendConversationMessageCommand(currentUser.UserId, threadId, request), cancellationToken));
});

app.MapDefaultEndpoints("messaging-api");

app.Run();

static IResult ToResult<T>(Result<T> result)
    => result.IsSuccess ? Results.Ok(result.Value) : Failure(result.Error!);

static IResult Failure(Error error)
{
    var statusCode = error.Code switch
    {
        var code when code.Contains("forbidden", StringComparison.OrdinalIgnoreCase) => StatusCodes.Status403Forbidden,
        var code when code.EndsWith("missing", StringComparison.OrdinalIgnoreCase) => StatusCodes.Status404NotFound,
        var code when code.Contains("conflict", StringComparison.OrdinalIgnoreCase) => StatusCodes.Status409Conflict,
        _ => StatusCodes.Status400BadRequest
    };

    return Results.Json(new { error = new { error.Code, error.Message } }, statusCode: statusCode);
}

public partial class Program;
