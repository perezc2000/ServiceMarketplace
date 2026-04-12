using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using ServiceMarketplace.AppFoundation.Auth;
using ServiceMarketplace.AppFoundation.Configuration;
using ServiceMarketplace.Contracts.Identity;
using ServiceMarketplace.Contracts.Messaging;
using ServiceMarketplace.Contracts.Marketplace;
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
            PartiesBaseUrl = "http://parties.test",
            MessagingBaseUrl = "http://messaging.test"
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
                PartiesBaseUrl = "http://parties.test",
                MessagingBaseUrl = "http://messaging.test"
            }));

        var result = await authApiClient.LoginAsync(
            new LoginRequest("provider@example.com", "password-123"),
            [SystemRoles.Customer],
            CancellationToken.None);

        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual("app.auth.insufficient_role", result.Error!.Code);
    }

    [TestMethod]
    public async Task AppAuthApiClient_MarketplaceMethods_UseMarketplaceBaseUrl_AndExpectedRoutes()
    {
        var handler = new StubHttpMessageHandler((request, cancellationToken) =>
        {
            var pathAndQuery = $"{request.RequestUri!.AbsolutePath}{request.RequestUri.Query}";

            return (request.Method.Method, request.RequestUri.AbsolutePath) switch
            {
                ("GET", "/api/marketplace/categories") => Task.FromResult(CreateJsonResponse<IReadOnlyList<ServiceCategoryResponse>>(
                [
                    new("category-1", "Residential Cleaning", "cleaning", null, true, "Home", ["cleaning"], 0, DateTime.UtcNow, DateTime.UtcNow)
                ])),
                ("POST", "/api/marketplace/me/offerings") => Task.FromResult(CreateJsonResponse(new ProviderOfferingSummaryResponse(
                    "offering-1",
                    "provider-1",
                    "category-1",
                    "Residential Cleaning",
                    "cleaning",
                    "Recurring home cleaning",
                    "Weekly recurring residential cleaning with kitchen, bathroom, and floor care included.",
                    "Fixed",
                    80m,
                    null,
                    null,
                    "USD",
                    120,
                    "ProviderCoverage",
                    "ProviderAvailability",
                    false,
                    false,
                    "Draft",
                    ["recurring", "cleaning"],
                    DateTime.UtcNow,
                    DateTime.UtcNow,
                    null))),
                ("GET", "/api/marketplace/offerings/search") => Task.FromResult(CreateJsonResponse(new SearchServiceOfferingsResponse(
                    [],
                    0,
                    "cleaning",
                    "cleaning",
                    "CCS-WEST",
                    50m,
                    120m,
                    null,
                    4.5m,
                    true,
                    true,
                    "price_desc"))),
                _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound))
            };
        });

        var authApiClient = new AppAuthApiClient(
            new HttpClient(handler),
            Options.Create(new ApiEndpointsOptions
            {
                IdentityBaseUrl = "http://identity.test",
                PartiesBaseUrl = "http://parties.test",
                MarketplaceBaseUrl = "http://marketplace.test",
                MessagingBaseUrl = "http://messaging.test"
            }));

        var categories = await authApiClient.ListMarketplaceCategoriesAsync(CancellationToken.None);
        var createOffering = await authApiClient.CreateProviderOfferingAsync(
            "access-token-123",
            new UpsertServiceOfferingRequest(
                "category-1",
                "Recurring home cleaning",
                "Weekly recurring residential cleaning with kitchen, bathroom, and floor care included.",
                "Fixed",
                80m,
                null,
                null,
                "USD",
                120,
                "ProviderCoverage",
                "ProviderAvailability",
                false,
                false,
                ["recurring", "cleaning"]),
            CancellationToken.None);
        var search = await authApiClient.SearchMarketplaceOfferingsAsync(
            new SearchServiceOfferingsRequest("cleaning", "cleaning", "CCS-WEST", 50m, 120m, null, 4.5m, true, true, "price_desc", 0, 12),
            CancellationToken.None);

        Assert.IsTrue(categories.IsSuccess);
        Assert.IsTrue(createOffering.IsSuccess);
        Assert.IsTrue(search.IsSuccess);

        CollectionAssert.Contains(handler.Requests, "GET:/api/marketplace/categories");
        CollectionAssert.Contains(handler.Requests, "POST:/api/marketplace/me/offerings");
        Assert.IsTrue(handler.Requests.Any(request => request.StartsWith("GET:/api/marketplace/offerings/search?", StringComparison.Ordinal)));
        Assert.IsTrue(handler.AuthHeaders["POST:/api/marketplace/me/offerings"]?.StartsWith("Bearer ", StringComparison.Ordinal) == true);

        var searchRequest = handler.Requests.Single(request => request.StartsWith("GET:/api/marketplace/offerings/search?", StringComparison.Ordinal));
        StringAssert.Contains(searchRequest, "query=cleaning");
        StringAssert.Contains(searchRequest, "categorySlug=cleaning");
        StringAssert.Contains(searchRequest, "coverageZoneCode=CCS-WEST");
        StringAssert.Contains(searchRequest, "minimumPrice=50");
        StringAssert.Contains(searchRequest, "maximumPrice=120");
        StringAssert.Contains(searchRequest, "minimumRating=4.5");
        StringAssert.Contains(searchRequest, "verifiedOnly=true");
        StringAssert.Contains(searchRequest, "instantBookOnly=true");
        StringAssert.Contains(searchRequest, "sortBy=price_desc");
    }

    [TestMethod]
    public async Task AppAuthApiClient_QuoteAndMessagingMethods_UseExpectedRoutes()
    {
        var utcNow = DateTime.SpecifyKind(new DateTime(2026, 4, 11, 10, 0, 0), DateTimeKind.Utc);
        var handler = new StubHttpMessageHandler((request, cancellationToken) =>
        {
            return (request.Method.Method, request.RequestUri!.AbsolutePath) switch
            {
                ("POST", "/api/marketplace/me/quote-requests") => Task.FromResult(CreateJsonResponse(new QuoteRequestSummaryResponse(
                    "request-1", "customer-1", "category-1", "Residential Cleaning", null, "CCS-WEST",
                    utcNow.AddDays(1), utcNow.AddDays(1).AddHours(2),
                    "Need a recurring residential cleaning visit for a two-bedroom apartment next week.",
                    "Standard", 50m, 120m, "USD", "Submitted",
                    ["provider-1"], [], 0, utcNow, utcNow, utcNow.AddDays(7), null, null, null))),
                ("GET", "/api/marketplace/me/quote-requests/request-1/comparison") => Task.FromResult(CreateJsonResponse(new QuoteComparisonResponse(
                    new QuoteRequestSummaryResponse(
                        "request-1", "customer-1", "category-1", "Residential Cleaning", null, "CCS-WEST",
                        utcNow.AddDays(1), utcNow.AddDays(1).AddHours(2),
                        "Need a recurring residential cleaning visit for a two-bedroom apartment next week.",
                        "Standard", 50m, 120m, "USD", "ProviderResponded",
                        ["provider-1"], [], 1, utcNow, utcNow, utcNow.AddDays(7), null, null, null),
                    [
                        new QuoteComparisonItemResponse(
                            "quote-1", "request-1", "provider-1", "user-provider-1", "provider-clean",
                            "Provider Clean", "Provider Clean LLC", "Verified provider", ["Verified provider"], true,
                            95m, "USD", utcNow.AddDays(2), utcNow.AddDays(2).AddHours(2),
                            "We can complete this in one visit.", false, "Submitted", utcNow, utcNow,
                            "quote-request-provider", "request-1:provider-1")
                    ],
                    null))),
                ("POST", "/api/marketplace/me/quote-requests/request-1/accept") => Task.FromResult(CreateJsonResponse(new QuoteComparisonResponse(
                    new QuoteRequestSummaryResponse(
                        "request-1", "customer-1", "category-1", "Residential Cleaning", null, "CCS-WEST",
                        utcNow.AddDays(1), utcNow.AddDays(1).AddHours(2),
                        "Need a recurring residential cleaning visit for a two-bedroom apartment next week.",
                        "Standard", 50m, 120m, "USD", "CustomerAccepted",
                        ["provider-1"], [], 1, utcNow, utcNow, utcNow.AddDays(7), utcNow.AddHours(1), "quote-1", "booking-1"),
                    [],
                    new BookingSummaryResponse("booking-1", "quote-1", "request-1", "customer-1", "provider-1", "provider-clean", "Provider Clean", "PendingConfirmation", utcNow.AddDays(2), utcNow.AddDays(2).AddHours(2), utcNow.AddHours(1))))),
                ("GET", "/api/marketplace/me/quote-inbox") => Task.FromResult(CreateJsonResponse<IReadOnlyList<ProviderQuoteInboxItemResponse>>(
                [
                    new("request-1", "user-customer-1", "category-1", "Residential Cleaning", null, "CCS-WEST", utcNow.AddDays(1), utcNow.AddDays(1).AddHours(2), "Need a recurring residential cleaning visit for a two-bedroom apartment next week.", "Standard", 50m, 120m, "USD", "Submitted", false, 0, utcNow, utcNow.AddDays(7))
                ])),
                ("POST", "/api/marketplace/me/quote-inbox/request-1/quotes") => Task.FromResult(CreateJsonResponse(new QuoteComparisonItemResponse(
                    "quote-1", "request-1", "provider-1", "user-provider-1", "provider-clean", "Provider Clean", "Provider Clean LLC",
                    "Verified provider", ["Verified provider"], true, 95m, "USD", utcNow.AddDays(2), utcNow.AddDays(2).AddHours(2),
                    "We can complete this in one visit.", false, "Submitted", utcNow, utcNow, "quote-request-provider", "request-1:provider-1"))),
                ("POST", "/api/messaging/conversations/ensure") => Task.FromResult(CreateJsonResponse(new ConversationThreadResponse(
                    "thread-1", "quote-request-provider", "request-1:provider-1", ["user-customer-1", "user-provider-1"], "Active", "Latest scope question", utcNow, utcNow))),
                ("GET", "/api/messaging/conversations/thread-1/messages") => Task.FromResult(CreateJsonResponse<IReadOnlyList<ConversationMessageResponse>>(
                [
                    new("message-1", "thread-1", "user-provider-1", "Can you confirm whether parking is available?", "Sent", utcNow, utcNow)
                ])),
                ("POST", "/api/messaging/conversations/thread-1/messages") => Task.FromResult(CreateJsonResponse(new ConversationMessageResponse(
                    "message-2", "thread-1", "user-customer-1", "Yes, guest parking is available.", "Sent", utcNow.AddMinutes(5), utcNow.AddMinutes(5)))),
                _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound))
            };
        });

        var authApiClient = new AppAuthApiClient(
            new HttpClient(handler),
            Options.Create(new ApiEndpointsOptions
            {
                IdentityBaseUrl = "http://identity.test",
                PartiesBaseUrl = "http://parties.test",
                MarketplaceBaseUrl = "http://marketplace.test",
                MessagingBaseUrl = "http://messaging.test"
            }));

        var createRequest = await authApiClient.CreateCustomerQuoteRequestAsync(
            "access-token-123",
            new CreateQuoteRequestRequest("category-1", null, "CCS-WEST", utcNow.AddDays(1), utcNow.AddDays(1).AddHours(2), "Need a recurring residential cleaning visit for a two-bedroom apartment next week.", "Standard", 50m, 120m, "USD", [], [], "request-key-1"),
            CancellationToken.None);
        var comparison = await authApiClient.GetCustomerQuoteComparisonAsync("access-token-123", "request-1", CancellationToken.None);
        var acceptance = await authApiClient.AcceptCustomerQuoteAsync("access-token-123", "request-1", new AcceptQuoteRequest("quote-1", "accept-key-1"), CancellationToken.None);
        var inbox = await authApiClient.ListProviderQuoteInboxAsync("access-token-123", CancellationToken.None);
        var providerQuote = await authApiClient.SubmitProviderQuoteAsync("access-token-123", "request-1", new SubmitProviderQuoteRequest(95m, "USD", utcNow.AddDays(2), utcNow.AddDays(2).AddHours(2), "We can complete this in one visit.", false, "quote-key-1"), CancellationToken.None);
        var thread = await authApiClient.EnsureConversationThreadAsync("access-token-123", new EnsureConversationThreadRequest("quote-request-provider", "request-1:provider-1", ["user-customer-1", "user-provider-1"]), CancellationToken.None);
        var messages = await authApiClient.ListConversationMessagesAsync("access-token-123", "thread-1", 25, CancellationToken.None);
        var sentMessage = await authApiClient.SendConversationMessageAsync("access-token-123", "thread-1", new SendConversationMessageRequest("Yes, guest parking is available.", "message-key-1"), CancellationToken.None);

        Assert.IsTrue(createRequest.IsSuccess);
        Assert.IsTrue(comparison.IsSuccess);
        Assert.IsTrue(acceptance.IsSuccess);
        Assert.IsTrue(inbox.IsSuccess);
        Assert.IsTrue(providerQuote.IsSuccess);
        Assert.IsTrue(thread.IsSuccess);
        Assert.IsTrue(messages.IsSuccess);
        Assert.IsTrue(sentMessage.IsSuccess);

        CollectionAssert.Contains(handler.Requests, "POST:/api/marketplace/me/quote-requests");
        CollectionAssert.Contains(handler.Requests, "GET:/api/marketplace/me/quote-requests/request-1/comparison");
        CollectionAssert.Contains(handler.Requests, "POST:/api/marketplace/me/quote-requests/request-1/accept");
        CollectionAssert.Contains(handler.Requests, "GET:/api/marketplace/me/quote-inbox");
        CollectionAssert.Contains(handler.Requests, "POST:/api/marketplace/me/quote-inbox/request-1/quotes");
        CollectionAssert.Contains(handler.Requests, "POST:/api/messaging/conversations/ensure");
        Assert.IsTrue(handler.Requests.Any(request => request.StartsWith("GET:/api/messaging/conversations/thread-1/messages?", StringComparison.Ordinal)));
        CollectionAssert.Contains(handler.Requests, "POST:/api/messaging/conversations/thread-1/messages");
        Assert.IsTrue(handler.AuthHeaders["POST:/api/messaging/conversations/ensure"]?.StartsWith("Bearer ", StringComparison.Ordinal) == true);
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
        public Dictionary<string, string?> AuthHeaders { get; } = new(StringComparer.Ordinal);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var requestKey = $"{request.Method}:{request.RequestUri!.AbsolutePath}{request.RequestUri.Query}";
            Requests.Add(requestKey);
            AuthHeaders[requestKey] = request.Headers.Authorization?.ToString();
            return await handler(request, cancellationToken);
        }
    }
}


