using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using ServiceMarketplace.Contracts.Notifications;
using ServiceMarketplace.Identity.Infrastructure;
using ServiceMarketplace.Notifications.Api.Composition;
using ServiceMarketplace.Notifications.Application;
using ServiceMarketplace.Notifications.Application.UseCases;
using ServiceMarketplace.Notifications.Infrastructure;
using ServiceMarketplace.Contracts.Foundation;
using ServiceMarketplace.ServiceDefaults.Authentication;
using ServiceMarketplace.ServiceDefaults.Hosting;
using ServiceMarketplace.SharedKernel.Configuration;
using ServiceMarketplace.SharedKernel.Results;
using ServiceMarketplace.SharedKernel.Security;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceMarketplaceApiDefaults("notifications-api");
var moduleApiOptions = builder.Services.BindModuleApiOptions(builder.Configuration, "notifications");
builder.Services.AddNotificationsApplication();
builder.Services.AddIdentityInfrastructure(builder.Configuration);
builder.Services.AddNotificationsInfrastructure(builder.Configuration);
builder.Services.AddHostedService<Stage08NotificationsDemoDataHostedService>();

var app = builder.Build();

app.UseServiceMarketplaceApiDefaults();
app.MapGet(moduleApiOptions.BasePath + "/foundation", [Authorize(Policy = AuthorizationPolicies.AuthenticatedUser)] (IOptions<SecurityOptions> securityOptions) =>
    Results.Ok(new ModuleFoundationResponse(
        "Notifications",
        "ready",
        moduleApiOptions.BasePath,
        securityOptions.Value.AuthenticationScheme,
        AuthorizationPolicies.RequiredRoles[AuthorizationPolicies.AuthenticatedUser])));

var notificationsGroup = app.MapGroup(moduleApiOptions.BasePath);

notificationsGroup.MapGet("/notifications", [Authorize(Policy = AuthorizationPolicies.AuthenticatedUser)] async (
    int? take,
    ICurrentUserAccessor currentUserAccessor,
    ListNotificationsHandler handler,
    CancellationToken cancellationToken) =>
{
    var currentUser = currentUserAccessor.GetCurrentUser();
    if (!currentUser.IsAuthenticated || string.IsNullOrWhiteSpace(currentUser.UserId))
    {
        return Results.Unauthorized();
    }

    return ToResult(await handler.HandleAsync(new ListNotificationsQuery(currentUser.UserId, take ?? 50), cancellationToken));
});

notificationsGroup.MapGet("/notifications/unread-count", [Authorize(Policy = AuthorizationPolicies.AuthenticatedUser)] async (
    ICurrentUserAccessor currentUserAccessor,
    GetUnreadNotificationCountHandler handler,
    CancellationToken cancellationToken) =>
{
    var currentUser = currentUserAccessor.GetCurrentUser();
    if (!currentUser.IsAuthenticated || string.IsNullOrWhiteSpace(currentUser.UserId))
    {
        return Results.Unauthorized();
    }

    return ToResult(await handler.HandleAsync(new GetUnreadNotificationCountQuery(currentUser.UserId), cancellationToken));
});

notificationsGroup.MapPost("/notifications/in-app", [Authorize(Policy = AuthorizationPolicies.AdminAccess)] async (
    CreateInAppNotificationRequest request,
    CreateInAppNotificationHandler handler,
    CancellationToken cancellationToken) =>
{
    return ToResult(await handler.HandleAsync(new CreateInAppNotificationCommand(request), cancellationToken));
});

notificationsGroup.MapPost("/notifications/{notificationId}/read", [Authorize(Policy = AuthorizationPolicies.AuthenticatedUser)] async (
    string notificationId,
    ICurrentUserAccessor currentUserAccessor,
    MarkNotificationReadHandler handler,
    CancellationToken cancellationToken) =>
{
    var currentUser = currentUserAccessor.GetCurrentUser();
    if (!currentUser.IsAuthenticated || string.IsNullOrWhiteSpace(currentUser.UserId))
    {
        return Results.Unauthorized();
    }

    return ToResult(await handler.HandleAsync(new MarkNotificationReadCommand(currentUser.UserId, notificationId), cancellationToken));
});

notificationsGroup.MapPost("/notifications/read-all", [Authorize(Policy = AuthorizationPolicies.AuthenticatedUser)] async (
    ICurrentUserAccessor currentUserAccessor,
    MarkAllNotificationsReadHandler handler,
    CancellationToken cancellationToken) =>
{
    var currentUser = currentUserAccessor.GetCurrentUser();
    if (!currentUser.IsAuthenticated || string.IsNullOrWhiteSpace(currentUser.UserId))
    {
        return Results.Unauthorized();
    }

    return ToResult(await handler.HandleAsync(new MarkAllNotificationsReadCommand(currentUser.UserId), cancellationToken));
});

app.MapDefaultEndpoints("notifications-api");

app.Run();

static IResult ToResult<T>(Result<T> result)
    => result.IsSuccess ? Results.Ok(result.Value) : Failure(result.Error);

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
