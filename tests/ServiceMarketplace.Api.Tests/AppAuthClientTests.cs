using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ServiceMarketplace.AppFoundation.Auth;
using ServiceMarketplace.AppFoundation.Configuration;
using ServiceMarketplace.Contracts.Identity;
using ServiceMarketplace.Contracts.Messaging;
using ServiceMarketplace.Contracts.Notifications;
using ServiceMarketplace.Contracts.Marketplace;
using ServiceMarketplace.Contracts.Parties;
using ServiceMarketplace.Contracts.Reputation;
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
            MessagingBaseUrl = "http://messaging.test",
            BookingBaseUrl = "http://booking.test"
        }));
        var sessionStore = new AppAuthSessionStore();
        var authBootstrapService = new AppAuthBootstrapService(
            sessionStore,
            authApiClient,
            new NoOpAppAuthSessionPersistence(),
            new NoOpAppBiometricAuthService(),
            NullLogger<AppAuthBootstrapService>.Instance);
        var sessionAuthService = new AppSessionAuthService(authApiClient, sessionStore, authBootstrapService);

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
                MessagingBaseUrl = "http://messaging.test",
                BookingBaseUrl = "http://booking.test"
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
        var createOfferingAuthHeader = handler.AuthHeaders["POST:/api/marketplace/me/offerings"];
        Assert.IsNotNull(createOfferingAuthHeader);
        StringAssert.StartsWith(createOfferingAuthHeader, "Bearer ");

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
                    new BookingSummaryResponse("booking-1", "AcceptedQuote", "quote-1", "request-1", null, "category-1", "Residential Cleaning", "customer-1", "provider-1", "provider-clean", "Provider Clean", "CCS-WEST", "PendingCustomerConfirmation", utcNow.AddDays(2), utcNow.AddDays(2).AddHours(2), 95m, "USD", false, utcNow.AddHours(1))))),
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
                ("GET", "/api/messaging/conversations") => Task.FromResult(CreateJsonResponse<IReadOnlyList<ConversationSummaryResponse>>(
                [
                    new("thread-1", "quote-request-provider", "request-1:provider-1", "Active", "Quote follow-up", "Parking and access details", "Latest scope question", utcNow, [new("user-customer-1", "Customer", "Customer")], 1)
                ])),
                ("GET", "/api/messaging/conversations/unread-count") => Task.FromResult(CreateJsonResponse(new ConversationUnreadCountResponse("user-customer-1", 1))),
                ("POST", "/api/messaging/conversations/thread-1/read") => Task.FromResult(CreateJsonResponse(new ConversationUnreadCountResponse("user-customer-1", 0))),
                ("GET", "/api/notifications/notifications") => Task.FromResult(CreateJsonResponse<IReadOnlyList<NotificationResponse>>(
                [
                    new("notification-1", "user-customer-1", "InApp", "MessageReceived", "stage08-message", "New message", "Your provider replied.", "Normal", "Sent", "ConversationId", "thread-1", false, utcNow, null, null, utcNow)
                ])),
                ("GET", "/api/notifications/notifications/unread-count") => Task.FromResult(CreateJsonResponse(new NotificationUnreadCountResponse("user-customer-1", 1))),
                ("POST", "/api/notifications/notifications/notification-1/read") => Task.FromResult(CreateJsonResponse(new NotificationResponse("notification-1", "user-customer-1", "InApp", "MessageReceived", "stage08-message", "New message", "Your provider replied.", "Normal", "Sent", "ConversationId", "thread-1", true, utcNow, utcNow.AddMinutes(1), null, utcNow))),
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
                MessagingBaseUrl = "http://messaging.test",
                NotificationsBaseUrl = "http://notifications.test"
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
        var conversations = await authApiClient.ListConversationsAsync("access-token-123", CancellationToken.None);
        var unreadMessages = await authApiClient.GetUnreadMessageCountAsync("access-token-123", CancellationToken.None);
        var readConversation = await authApiClient.MarkConversationReadAsync("access-token-123", "thread-1", CancellationToken.None);
        var notifications = await authApiClient.ListNotificationsAsync("access-token-123", 25, CancellationToken.None);
        var unreadNotifications = await authApiClient.GetUnreadNotificationCountAsync("access-token-123", CancellationToken.None);
        var readNotification = await authApiClient.MarkNotificationReadAsync("access-token-123", "notification-1", CancellationToken.None);

        Assert.IsTrue(createRequest.IsSuccess);
        Assert.IsTrue(comparison.IsSuccess);
        Assert.IsTrue(acceptance.IsSuccess);
        Assert.IsTrue(inbox.IsSuccess);
        Assert.IsTrue(providerQuote.IsSuccess);
        Assert.IsTrue(thread.IsSuccess);
        Assert.IsTrue(messages.IsSuccess);
        Assert.IsTrue(sentMessage.IsSuccess);
        Assert.IsTrue(conversations.IsSuccess);
        Assert.IsTrue(unreadMessages.IsSuccess);
        Assert.IsTrue(readConversation.IsSuccess);
        Assert.IsTrue(notifications.IsSuccess);
        Assert.IsTrue(unreadNotifications.IsSuccess);
        Assert.IsTrue(readNotification.IsSuccess);

        CollectionAssert.Contains(handler.Requests, "POST:/api/marketplace/me/quote-requests");
        CollectionAssert.Contains(handler.Requests, "GET:/api/marketplace/me/quote-requests/request-1/comparison");
        CollectionAssert.Contains(handler.Requests, "POST:/api/marketplace/me/quote-requests/request-1/accept");
        CollectionAssert.Contains(handler.Requests, "GET:/api/marketplace/me/quote-inbox");
        CollectionAssert.Contains(handler.Requests, "POST:/api/marketplace/me/quote-inbox/request-1/quotes");
        CollectionAssert.Contains(handler.Requests, "POST:/api/messaging/conversations/ensure");
        Assert.IsTrue(handler.Requests.Any(request => request.StartsWith("GET:/api/messaging/conversations/thread-1/messages?", StringComparison.Ordinal)));
        CollectionAssert.Contains(handler.Requests, "POST:/api/messaging/conversations/thread-1/messages");
        CollectionAssert.Contains(handler.Requests, "GET:/api/messaging/conversations");
        CollectionAssert.Contains(handler.Requests, "GET:/api/messaging/conversations/unread-count");
        CollectionAssert.Contains(handler.Requests, "POST:/api/messaging/conversations/thread-1/read");
        Assert.IsTrue(handler.Requests.Any(request => request.StartsWith("GET:/api/notifications/notifications?", StringComparison.Ordinal)));
        CollectionAssert.Contains(handler.Requests, "GET:/api/notifications/notifications/unread-count");
        CollectionAssert.Contains(handler.Requests, "POST:/api/notifications/notifications/notification-1/read");
        var ensureConversationAuthHeader = handler.AuthHeaders["POST:/api/messaging/conversations/ensure"];
        Assert.IsNotNull(ensureConversationAuthHeader);
        StringAssert.StartsWith(ensureConversationAuthHeader, "Bearer ");
    }

    [TestMethod]
    public async Task AppAuthApiClient_BookingMethods_UseExpectedRoutes()
    {
        var utcNow = DateTime.SpecifyKind(new DateTime(2026, 4, 12, 9, 0, 0), DateTimeKind.Utc);
        var bookingSummary = new BookingSummaryResponse(
            "booking-1",
            "InstantBooking",
            null,
            null,
            "offering-1",
            "category-1",
            "Recurring home cleaning",
            "customer-1",
            "provider-1",
            "provider-clean",
            "Provider Clean",
            "CCS-WEST",
            "AwaitingProviderConfirmation",
            utcNow.AddDays(1),
            utcNow.AddDays(1).AddHours(2),
            80m,
            "USD",
            false,
            utcNow);
        var bookingDetail = new BookingDetailResponse(
            "booking-1",
            "InstantBooking",
            null,
            null,
            "offering-1",
            "category-1",
            "Recurring home cleaning",
            "customer-1",
            "provider-1",
            "provider-clean",
            "Provider Clean",
            "CCS-WEST",
            utcNow.AddDays(1),
            utcNow.AddDays(1).AddHours(2),
            new BookingAddressResponse("123 Main Street", null, "Caracas", "Distrito Capital", "1010", "VE", "Service"),
            80m,
            "USD",
            "Fixed",
            false,
            "Customer note",
            "Provider note",
            "AwaitingProviderConfirmation",
            utcNow,
            utcNow,
            null,
            null,
            null,
            null,
            null,
            null,
            [],
            null,
            [new BookingStatusHistoryItemResponse("AwaitingProviderConfirmation", "System", "Created", "Booking created from InstantBooking.", utcNow)],
            new BookingAvailableActionsResponse(
                true,
                true,
                true,
                false,
                false,
                false,
                true,
                true,
                true,
                false,
                false,
                false,
                false,
                false));

        var handler = new StubHttpMessageHandler((request, cancellationToken) =>
        {
            return (request.Method.Method, request.RequestUri!.AbsolutePath) switch
            {
                ("GET", "/api/booking/me/customer-bookings") => Task.FromResult(CreateJsonResponse<IReadOnlyList<BookingSummaryResponse>>([bookingSummary])),
                ("POST", "/api/booking/me/customer-bookings/instant") => Task.FromResult(CreateJsonResponse(bookingDetail)),
                ("GET", "/api/booking/me/customer-bookings/booking-1") => Task.FromResult(CreateJsonResponse(bookingDetail)),
                ("POST", "/api/booking/me/customer-bookings/booking-1/confirm") => Task.FromResult(CreateJsonResponse(bookingDetail with { Status = "AwaitingProviderConfirmation", ConfirmedUtc = utcNow.AddMinutes(5) })),
                ("POST", "/api/booking/me/customer-bookings/booking-1/cancel") => Task.FromResult(CreateJsonResponse(bookingDetail with { Status = "Cancelled", CancelledUtc = utcNow.AddMinutes(10), CancellationReason = "Customer changed plans." })),
                ("POST", "/api/booking/me/customer-bookings/booking-1/reschedule") => Task.FromResult(CreateJsonResponse(bookingDetail with { Status = "ReschedulePending", ActiveRescheduleProposal = new BookingRescheduleProposalResponse("Customer", utcNow.AddDays(2), utcNow.AddDays(2).AddHours(2), "Need a later window.", "AwaitingProviderConfirmation", utcNow.AddMinutes(15)) })),
                ("POST", "/api/booking/me/customer-bookings/booking-1/reschedule/accept") => Task.FromResult(CreateJsonResponse(bookingDetail with { Status = "AwaitingProviderConfirmation" })),
                ("POST", "/api/booking/me/customer-bookings/booking-1/reschedule/decline") => Task.FromResult(CreateJsonResponse(bookingDetail with { Status = "AwaitingProviderConfirmation" })),
                ("GET", "/api/reputation/me/bookings/booking-1/review") => Task.FromResult(CreateJsonResponse(new CustomerBookingReviewContextResponse("booking-1", "provider-1", "customer-1", true, null))),
                ("POST", "/api/reputation/me/bookings/booking-1/review") => Task.FromResult(CreateJsonResponse(new CustomerBookingReviewContextResponse("booking-1", "provider-1", "customer-1", false, new ReviewResponse("review-1", "booking-1", "provider-1", "customer-1", 5, "Great service.", "Active", utcNow.AddDays(1), null)))),
                ("GET", "/api/booking/me/provider-bookings") => Task.FromResult(CreateJsonResponse<IReadOnlyList<BookingSummaryResponse>>([bookingSummary])),
                ("GET", "/api/booking/me/provider-bookings/booking-1") => Task.FromResult(CreateJsonResponse(bookingDetail)),
                ("POST", "/api/booking/me/provider-bookings/booking-1/accept") => Task.FromResult(CreateJsonResponse(bookingDetail with { Status = "Confirmed", ConfirmedUtc = utcNow.AddMinutes(20) })),
                ("POST", "/api/booking/me/provider-bookings/booking-1/reject") => Task.FromResult(CreateJsonResponse(bookingDetail with { Status = "Cancelled", CancelledUtc = utcNow.AddMinutes(21), CancellationReason = "Provider unavailable." })),
                ("POST", "/api/booking/me/provider-bookings/booking-1/reschedule") => Task.FromResult(CreateJsonResponse(bookingDetail with { Status = "ReschedulePending", ActiveRescheduleProposal = new BookingRescheduleProposalResponse("Provider", utcNow.AddDays(2), utcNow.AddDays(2).AddHours(2), "Can we move this out one day?", "Confirmed", utcNow.AddMinutes(25)) })),
                ("POST", "/api/booking/me/provider-bookings/booking-1/reschedule/accept") => Task.FromResult(CreateJsonResponse(bookingDetail with { Status = "Confirmed" })),
                ("POST", "/api/booking/me/provider-bookings/booking-1/reschedule/decline") => Task.FromResult(CreateJsonResponse(bookingDetail with { Status = "Confirmed" })),
                ("POST", "/api/booking/me/provider-bookings/booking-1/start") => Task.FromResult(CreateJsonResponse(bookingDetail with { Status = "InProgress", StartedUtc = utcNow.AddDays(1) })),
                ("POST", "/api/booking/me/provider-bookings/booking-1/evidence") => Task.FromResult(CreateJsonResponse(bookingDetail with { CompletionEvidenceStorageKeys = ["evidence/photo-1"] })),
                ("POST", "/api/booking/me/provider-bookings/booking-1/complete") => Task.FromResult(CreateJsonResponse(bookingDetail with { Status = "Completed", CompletedUtc = utcNow.AddDays(1).AddHours(2), CompletionSummary = "Completed successfully.", CompletionEvidenceStorageKeys = ["evidence/photo-1"] })),
                ("GET", "/api/booking/me/provider-booking-schedule") => Task.FromResult(CreateJsonResponse(new ProviderBookingScheduleResponse(
                    [new AvailabilityWindowInput(DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(18, 0))],
                    [new TimeRangeInput(utcNow.AddDays(3), utcNow.AddDays(3).AddHours(2))],
                    [bookingSummary]))),
                ("GET", "/api/booking/admin/bookings") => Task.FromResult(CreateJsonResponse<IReadOnlyList<BookingSummaryResponse>>([bookingSummary])),
                ("GET", "/api/booking/admin/bookings/booking-1") => Task.FromResult(CreateJsonResponse(bookingDetail)),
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
                ReputationBaseUrl = "http://reputation.test",
                MessagingBaseUrl = "http://messaging.test",
                BookingBaseUrl = "http://booking.test"
            }));

        Assert.IsTrue((await authApiClient.ListCustomerBookingsAsync("access-token-123", CancellationToken.None)).IsSuccess);
        Assert.IsTrue((await authApiClient.CreateInstantBookingAsync("access-token-123", new CreateInstantBookingRequest("offering-1", "CCS-WEST", utcNow.AddDays(1), utcNow.AddDays(1).AddHours(2), new BookingAddressRequest("123 Main Street", null, "Caracas", "Distrito Capital", "1010", "VE", "Service"), "Customer note", "instant-booking-idem"), CancellationToken.None)).IsSuccess);
        Assert.IsTrue((await authApiClient.GetCustomerBookingAsync("access-token-123", "booking-1", CancellationToken.None)).IsSuccess);
        Assert.IsTrue((await authApiClient.ConfirmCustomerBookingAsync("access-token-123", "booking-1", new ConfirmCustomerBookingRequest(new BookingAddressRequest("123 Main Street", null, "Caracas", "Distrito Capital", "1010", "VE", "Service"), "Confirmed", "confirm-booking-idem"), CancellationToken.None)).IsSuccess);
        Assert.IsTrue((await authApiClient.CancelCustomerBookingAsync("access-token-123", "booking-1", new CancelBookingRequest("Customer changed plans.", "cancel-booking-idem"), CancellationToken.None)).IsSuccess);
        Assert.IsTrue((await authApiClient.RequestCustomerBookingRescheduleAsync("access-token-123", "booking-1", new RescheduleBookingRequest(utcNow.AddDays(2), utcNow.AddDays(2).AddHours(2), "Need a later window.", "customer-reschedule-idem"), CancellationToken.None)).IsSuccess);
        Assert.IsTrue((await authApiClient.AcceptCustomerBookingRescheduleAsync("access-token-123", "booking-1", CancellationToken.None)).IsSuccess);
        Assert.IsTrue((await authApiClient.DeclineCustomerBookingRescheduleAsync("access-token-123", "booking-1", CancellationToken.None)).IsSuccess);
        Assert.IsTrue((await authApiClient.GetCustomerBookingReviewContextAsync("access-token-123", "booking-1", CancellationToken.None)).IsSuccess);
        Assert.IsTrue((await authApiClient.CreateCustomerBookingReviewAsync("access-token-123", "booking-1", new CreateReviewRequest(5, "Great service.", "review-booking-idem"), CancellationToken.None)).IsSuccess);
        Assert.IsTrue((await authApiClient.ListProviderBookingsAsync("access-token-123", CancellationToken.None)).IsSuccess);
        Assert.IsTrue((await authApiClient.GetProviderBookingAsync("access-token-123", "booking-1", CancellationToken.None)).IsSuccess);
        Assert.IsTrue((await authApiClient.AcceptProviderBookingAsync("access-token-123", "booking-1", new ProviderBookingDecisionRequest("Accepted", "provider-accept-idem"), CancellationToken.None)).IsSuccess);
        Assert.IsTrue((await authApiClient.RejectProviderBookingAsync("access-token-123", "booking-1", new RejectBookingRequest("Provider unavailable.", "provider-reject-idem"), CancellationToken.None)).IsSuccess);
        Assert.IsTrue((await authApiClient.RequestProviderBookingRescheduleAsync("access-token-123", "booking-1", new RescheduleBookingRequest(utcNow.AddDays(2), utcNow.AddDays(2).AddHours(2), "Can we move this out one day?", "provider-reschedule-idem"), CancellationToken.None)).IsSuccess);
        Assert.IsTrue((await authApiClient.AcceptProviderBookingRescheduleAsync("access-token-123", "booking-1", CancellationToken.None)).IsSuccess);
        Assert.IsTrue((await authApiClient.DeclineProviderBookingRescheduleAsync("access-token-123", "booking-1", CancellationToken.None)).IsSuccess);
        Assert.IsTrue((await authApiClient.StartProviderBookingAsync("access-token-123", "booking-1", CancellationToken.None)).IsSuccess);
        Assert.IsTrue((await authApiClient.UploadProviderBookingEvidenceAsync("access-token-123", "booking-1", new UploadBookingEvidenceRequest(["evidence/photo-1"], "evidence-booking-idem"), CancellationToken.None)).IsSuccess);
        Assert.IsTrue((await authApiClient.CompleteProviderBookingAsync("access-token-123", "booking-1", new CompleteBookingRequest("Completed successfully.", ["evidence/photo-1"], "complete-booking-idem"), CancellationToken.None)).IsSuccess);
        Assert.IsTrue((await authApiClient.GetProviderBookingScheduleAsync("access-token-123", CancellationToken.None)).IsSuccess);
        Assert.IsTrue((await authApiClient.ListAdminBookingsAsync("access-token-123", null, CancellationToken.None)).IsSuccess);
        Assert.IsTrue((await authApiClient.GetAdminBookingAsync("access-token-123", "booking-1", CancellationToken.None)).IsSuccess);

        CollectionAssert.Contains(handler.Requests, "GET:/api/booking/me/customer-bookings");
        CollectionAssert.Contains(handler.Requests, "POST:/api/booking/me/customer-bookings/instant");
        CollectionAssert.Contains(handler.Requests, "GET:/api/booking/me/customer-bookings/booking-1");
        CollectionAssert.Contains(handler.Requests, "POST:/api/booking/me/customer-bookings/booking-1/confirm");
        CollectionAssert.Contains(handler.Requests, "POST:/api/booking/me/customer-bookings/booking-1/cancel");
        CollectionAssert.Contains(handler.Requests, "POST:/api/booking/me/customer-bookings/booking-1/reschedule");
        CollectionAssert.Contains(handler.Requests, "POST:/api/booking/me/customer-bookings/booking-1/reschedule/accept");
        CollectionAssert.Contains(handler.Requests, "POST:/api/booking/me/customer-bookings/booking-1/reschedule/decline");
        CollectionAssert.Contains(handler.Requests, "GET:/api/reputation/me/bookings/booking-1/review");
        CollectionAssert.Contains(handler.Requests, "POST:/api/reputation/me/bookings/booking-1/review");
        CollectionAssert.Contains(handler.Requests, "GET:/api/booking/me/provider-bookings");
        CollectionAssert.Contains(handler.Requests, "GET:/api/booking/me/provider-bookings/booking-1");
        CollectionAssert.Contains(handler.Requests, "POST:/api/booking/me/provider-bookings/booking-1/accept");
        CollectionAssert.Contains(handler.Requests, "POST:/api/booking/me/provider-bookings/booking-1/reject");
        CollectionAssert.Contains(handler.Requests, "POST:/api/booking/me/provider-bookings/booking-1/reschedule");
        CollectionAssert.Contains(handler.Requests, "POST:/api/booking/me/provider-bookings/booking-1/reschedule/accept");
        CollectionAssert.Contains(handler.Requests, "POST:/api/booking/me/provider-bookings/booking-1/reschedule/decline");
        CollectionAssert.Contains(handler.Requests, "POST:/api/booking/me/provider-bookings/booking-1/start");
        CollectionAssert.Contains(handler.Requests, "POST:/api/booking/me/provider-bookings/booking-1/evidence");
        CollectionAssert.Contains(handler.Requests, "POST:/api/booking/me/provider-bookings/booking-1/complete");
        CollectionAssert.Contains(handler.Requests, "GET:/api/booking/me/provider-booking-schedule");
        CollectionAssert.Contains(handler.Requests, "GET:/api/booking/admin/bookings");
        CollectionAssert.Contains(handler.Requests, "GET:/api/booking/admin/bookings/booking-1");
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
