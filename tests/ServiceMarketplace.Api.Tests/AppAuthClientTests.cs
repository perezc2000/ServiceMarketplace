using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using ServiceMarketplace.AppFoundation.Auth;
using ServiceMarketplace.AppFoundation.Configuration;
using ServiceMarketplace.Contracts.Identity;
using ServiceMarketplace.Contracts.Parties;
using ServiceMarketplace.Contracts.Security;

namespace ServiceMarketplace.Api.Tests;

[TestClass]
public sealed class AppAuthClientTests
{
    [TestMethod]
    public async Task AppSessionAuthService_LoginAndLogout_ManageSessionAgainstSharedApis()
    {
        var handler = new StubHttpMessageHandler((request, cancellationToken) =>
        {
            var path = request.RequestUri!.AbsolutePath;

            return (request.Method.Method, path) switch
            {
                ("POST", "/api/identity/login") => Task.FromResult(CreateJsonResponse(new AccessSessionResponse(
                    new AccessUserResponse("user-123", "customer@example.com", [SystemRoles.Customer], [SystemPermissions.AccessCustomerSurface], true),
                    "access-token-123",
                    "refresh-token-123",
                    DateTime.UtcNow.AddHours(1),
                    DateTime.UtcNow.AddDays(1)))),
                ("GET", "/api/parties/me") => Task.FromResult(CreateJsonResponse(new CurrentUserProfileResponse(
                    "user-123",
                    "customer@example.com",
                    "Customer Example",
                    "customer-profile-123",
                    null,
                    [SystemRoles.Customer],
                    [SystemPermissions.AccessCustomerSurface],
                    true,
                    null,
                    null,
                    false))),
                ("POST", "/api/identity/logout") => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent)),
                _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound))
            };
        });

        var httpClient = new HttpClient(handler);
        var authApiClient = new AppAuthApiClient(httpClient, Options.Create(new ApiEndpointsOptions
        {
            IdentityBaseUrl = "http://identity.test",
            PartiesBaseUrl = "http://parties.test"
        }));
        var sessionStore = new AppAuthSessionStore();
        var sessionAuthService = new AppSessionAuthService(authApiClient, sessionStore);

        var login = await sessionAuthService.LoginAsync(
            new LoginRequest("customer@example.com", "password-123"),
            [SystemRoles.Customer],
            CancellationToken.None);

        Assert.IsTrue(login.IsSuccess);
        Assert.IsTrue(sessionStore.IsAuthenticated);
        Assert.AreEqual("user-123", sessionStore.Session!.User.UserId);
        Assert.AreEqual("customer-profile-123", sessionStore.Session.User.CustomerProfileId);
        Assert.IsTrue(sessionStore.HasAnyRole(SystemRoles.Customer));

        await sessionAuthService.LogoutAsync(CancellationToken.None);

        Assert.IsFalse(sessionStore.IsAuthenticated);
        CollectionAssert.AreEquivalent(
            new[] { "POST:/api/identity/login", "GET:/api/parties/me", "POST:/api/identity/logout" },
            handler.Requests.ToArray());
    }

    [TestMethod]
    public async Task AppAuthApiClient_LoginAsync_RejectsAccountsWithoutAllowedRole()
    {
        var handler = new StubHttpMessageHandler((request, cancellationToken) =>
        {
            var path = request.RequestUri!.AbsolutePath;
            return (request.Method.Method, path) switch
            {
                ("POST", "/api/identity/login") => Task.FromResult(CreateJsonResponse(new AccessSessionResponse(
                    new AccessUserResponse("user-999", "provider@example.com", [SystemRoles.Professional], [SystemPermissions.AccessCustomerSurface], true),
                    "access-token-999",
                    "refresh-token-999",
                    DateTime.UtcNow.AddHours(1),
                    DateTime.UtcNow.AddDays(1)))),
                ("GET", "/api/parties/me") => Task.FromResult(CreateJsonResponse(new CurrentUserProfileResponse(
                    "user-999",
                    "provider@example.com",
                    "Provider Example",
                    null,
                    "provider-profile-999",
                    [SystemRoles.Professional],
                    [SystemPermissions.AccessCustomerSurface],
                    true,
                    "provider-example",
                    "Provider Example",
                    true))),
                _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound))
            };
        });

        var authApiClient = new AppAuthApiClient(
            new HttpClient(handler),
            Options.Create(new ApiEndpointsOptions
            {
                IdentityBaseUrl = "http://identity.test",
                PartiesBaseUrl = "http://parties.test"
            }));

        var result = await authApiClient.LoginAsync(
            new LoginRequest("provider@example.com", "password-123"),
            [SystemRoles.Customer],
            CancellationToken.None);

        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual("app.auth.insufficient_role", result.Error!.Code);
    }

    private static HttpResponseMessage CreateJsonResponse<T>(T payload)
        => new(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(payload, options: new JsonSerializerOptions(JsonSerializerDefaults.Web))
        };

    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler)
        : HttpMessageHandler
    {
        public List<string> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add($"{request.Method}:{request.RequestUri!.AbsolutePath}");
            return await handler(request, cancellationToken);
        }
    }
}


