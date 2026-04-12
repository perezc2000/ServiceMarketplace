using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Extensions.Options;
using ServiceMarketplace.AppFoundation.Configuration;
using ServiceMarketplace.Contracts.Identity;
using ServiceMarketplace.Contracts.Messaging;
using ServiceMarketplace.Contracts.Marketplace;
using ServiceMarketplace.Contracts.Parties;
using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.AppFoundation.Auth;

public sealed class AppAuthApiClient(HttpClient httpClient, IOptions<ApiEndpointsOptions> endpointOptions)
{
    public async Task<Result<AppAuthSession>> LoginAsync(
        LoginRequest request,
        IReadOnlyCollection<string> allowedRoles,
        CancellationToken cancellationToken,
        string? identityBaseUrl = null,
        string? partiesBaseUrl = null)
    {
        var accessResult = await PostAsync<LoginRequest, AccessSessionResponse>(
            ResolveIdentityBaseUrl(identityBaseUrl),
            "/api/identity/login",
            request,
            cancellationToken);

        if (accessResult.IsFailure)
        {
            return Result<AppAuthSession>.Failure(accessResult.Error!);
        }

        var profileResult = await GetCurrentProfileAsync(accessResult.Value!.AccessToken, cancellationToken, partiesBaseUrl);
        if (profileResult.IsFailure)
        {
            return Result<AppAuthSession>.Failure(profileResult.Error!);
        }

        if (!profileResult.Value!.Roles.Any(role => allowedRoles.Contains(role, StringComparer.OrdinalIgnoreCase)))
        {
            return Result<AppAuthSession>.Failure(new Error("app.auth.insufficient_role", "This account does not have access to the requested application surface."));
        }

        return Result<AppAuthSession>.Success(BuildSession(profileResult.Value, accessResult.Value));
    }

    public Task<Result<PartyProfileResponse>> RegisterCustomerAsync(RegisterCustomerRequest request, CancellationToken cancellationToken, string? partiesBaseUrl = null)
        => PostAsync<RegisterCustomerRequest, PartyProfileResponse>(
            ResolvePartiesBaseUrl(partiesBaseUrl),
            "/api/parties/register/customer",
            request,
            cancellationToken);

    public Task<Result<PartyProfileResponse>> RegisterProviderAsync(RegisterProviderRequest request, CancellationToken cancellationToken, string? partiesBaseUrl = null)
        => PostAsync<RegisterProviderRequest, PartyProfileResponse>(
            ResolvePartiesBaseUrl(partiesBaseUrl),
            "/api/parties/register/provider",
            request,
            cancellationToken);

    public Task<Result<PartyProfileResponse>> BootstrapAdminAsync(BootstrapAdminRequest request, CancellationToken cancellationToken, string? partiesBaseUrl = null)
        => PostAsync<BootstrapAdminRequest, PartyProfileResponse>(
            ResolvePartiesBaseUrl(partiesBaseUrl),
            "/api/parties/bootstrap/admin",
            request,
            cancellationToken);

    public async Task<Result> LogoutAsync(string refreshToken, CancellationToken cancellationToken, string? identityBaseUrl = null)
    {
        var result = await PostAsync<LogoutRequest, EmptyApiResponse>(
            ResolveIdentityBaseUrl(identityBaseUrl),
            "/api/identity/logout",
            new LogoutRequest(refreshToken),
            cancellationToken,
            treatNoContentAsSuccess: true);

        return result.IsFailure ? Result.Failure(result.Error!) : Result.Success();
    }

    public async Task<Result<CurrentUserProfileResponse>> GetCurrentProfileAsync(string accessToken, CancellationToken cancellationToken, string? partiesBaseUrl = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, Combine(ResolvePartiesBaseUrl(partiesBaseUrl), "/api/parties/me"));
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        return await ReadResponseAsync<CurrentUserProfileResponse>(response, cancellationToken);
    }

    public async Task<Result<CurrentUserProfileResponse>> UpdateCustomerProfileAsync(string accessToken, UpdateCustomerProfileRequest request, CancellationToken cancellationToken, string? partiesBaseUrl = null)
        => await SendAuthorizedAsync<UpdateCustomerProfileRequest, CurrentUserProfileResponse>(
            HttpMethod.Put,
            "/api/parties/me/customer-profile",
            accessToken,
            request,
            ResolvePartiesBaseUrl(partiesBaseUrl),
            cancellationToken);

    public async Task<Result<CurrentUserProfileResponse>> UpdateProviderProfileAsync(string accessToken, UpdateProviderProfileRequest request, CancellationToken cancellationToken, string? partiesBaseUrl = null)
        => await SendAuthorizedAsync<UpdateProviderProfileRequest, CurrentUserProfileResponse>(
            HttpMethod.Put,
            "/api/parties/me/provider-profile",
            accessToken,
            request,
            ResolvePartiesBaseUrl(partiesBaseUrl),
            cancellationToken);

    public async Task<Result<ProviderOnboardingResponse>> GetCurrentProviderOnboardingAsync(string accessToken, CancellationToken cancellationToken, string? partiesBaseUrl = null)
        => await SendAuthorizedAsync<object?, ProviderOnboardingResponse>(
            HttpMethod.Get,
            "/api/parties/me/provider-onboarding",
            accessToken,
            null,
            ResolvePartiesBaseUrl(partiesBaseUrl),
            cancellationToken);

    public async Task<Result<ProviderOnboardingResponse>> UpdateProviderOnboardingAsync(string accessToken, UpdateProviderProfileRequest request, CancellationToken cancellationToken, string? partiesBaseUrl = null)
        => await SendAuthorizedAsync<UpdateProviderProfileRequest, ProviderOnboardingResponse>(
            HttpMethod.Put,
            "/api/parties/me/provider-onboarding",
            accessToken,
            request,
            ResolvePartiesBaseUrl(partiesBaseUrl),
            cancellationToken);

    public async Task<Result<ProviderDocumentResponse>> UploadProviderDocumentAsync(string accessToken, UploadProviderDocumentRequest request, CancellationToken cancellationToken, string? partiesBaseUrl = null)
        => await SendAuthorizedAsync<UploadProviderDocumentRequest, ProviderDocumentResponse>(
            HttpMethod.Post,
            "/api/parties/me/provider-onboarding/documents",
            accessToken,
            request,
            ResolvePartiesBaseUrl(partiesBaseUrl),
            cancellationToken);

    public async Task<Result<ProviderOnboardingResponse>> SubmitProviderForReviewAsync(string accessToken, SubmitProviderOnboardingRequest request, CancellationToken cancellationToken, string? partiesBaseUrl = null)
        => await SendAuthorizedAsync<SubmitProviderOnboardingRequest, ProviderOnboardingResponse>(
            HttpMethod.Post,
            "/api/parties/me/provider-onboarding/submit",
            accessToken,
            request,
            ResolvePartiesBaseUrl(partiesBaseUrl),
            cancellationToken);

    public async Task<Result<IReadOnlyList<ProviderReviewQueueItemResponse>>> ListProviderReviewQueueAsync(string accessToken, CancellationToken cancellationToken, string? partiesBaseUrl = null)
        => await SendAuthorizedAsync<object?, IReadOnlyList<ProviderReviewQueueItemResponse>>(
            HttpMethod.Get,
            "/api/parties/admin/provider-reviews",
            accessToken,
            null,
            ResolvePartiesBaseUrl(partiesBaseUrl),
            cancellationToken);

    public async Task<Result<ProviderReviewSubmissionResponse>> GetProviderReviewSubmissionAsync(string accessToken, string providerProfileId, CancellationToken cancellationToken, string? partiesBaseUrl = null)
        => await SendAuthorizedAsync<object?, ProviderReviewSubmissionResponse>(
            HttpMethod.Get,
            $"/api/parties/admin/provider-reviews/{providerProfileId}",
            accessToken,
            null,
            ResolvePartiesBaseUrl(partiesBaseUrl),
            cancellationToken);

    public async Task<Result<ProviderReviewSubmissionResponse>> ReviewProviderAsync(string accessToken, string providerProfileId, ReviewProviderVerificationRequest request, CancellationToken cancellationToken, string? partiesBaseUrl = null)
        => await SendAuthorizedAsync<ReviewProviderVerificationRequest, ProviderReviewSubmissionResponse>(
            HttpMethod.Post,
            $"/api/parties/admin/provider-reviews/{providerProfileId}",
            accessToken,
            request,
            ResolvePartiesBaseUrl(partiesBaseUrl),
            cancellationToken);

    public Task<Result<ProviderPublicProfileResponse>> GetProviderPublicProfileAsync(string publicSlug, CancellationToken cancellationToken, string? partiesBaseUrl = null)
        => GetAsync<ProviderPublicProfileResponse>(
            ResolvePartiesBaseUrl(partiesBaseUrl),
            $"/api/parties/providers/{publicSlug}",
            cancellationToken);

    public Task<Result<IReadOnlyList<ServiceCategoryResponse>>> ListMarketplaceCategoriesAsync(CancellationToken cancellationToken, string? marketplaceBaseUrl = null)
        => GetAsync<IReadOnlyList<ServiceCategoryResponse>>(
            ResolveMarketplaceBaseUrl(marketplaceBaseUrl),
            "/api/marketplace/categories",
            cancellationToken);

    public Task<Result<IReadOnlyList<ServiceCategoryResponse>>> ListMarketplaceCategoriesForAdminAsync(string accessToken, CancellationToken cancellationToken, string? marketplaceBaseUrl = null)
        => SendAuthorizedAsync<object?, IReadOnlyList<ServiceCategoryResponse>>(
            HttpMethod.Get,
            "/api/marketplace/admin/categories",
            accessToken,
            null,
            ResolveMarketplaceBaseUrl(marketplaceBaseUrl),
            cancellationToken);

    public Task<Result<ServiceCategoryResponse>> CreateMarketplaceCategoryAsync(string accessToken, UpsertServiceCategoryRequest request, CancellationToken cancellationToken, string? marketplaceBaseUrl = null)
        => SendAuthorizedAsync<UpsertServiceCategoryRequest, ServiceCategoryResponse>(
            HttpMethod.Post,
            "/api/marketplace/admin/categories",
            accessToken,
            request,
            ResolveMarketplaceBaseUrl(marketplaceBaseUrl),
            cancellationToken);

    public Task<Result<ServiceCategoryResponse>> UpdateMarketplaceCategoryAsync(string accessToken, string categoryId, UpsertServiceCategoryRequest request, CancellationToken cancellationToken, string? marketplaceBaseUrl = null)
        => SendAuthorizedAsync<UpsertServiceCategoryRequest, ServiceCategoryResponse>(
            HttpMethod.Put,
            $"/api/marketplace/admin/categories/{categoryId}",
            accessToken,
            request,
            ResolveMarketplaceBaseUrl(marketplaceBaseUrl),
            cancellationToken);

    public Task<Result<ServiceCategoryResponse>> SetMarketplaceCategoryActivationAsync(string accessToken, string categoryId, bool isActive, CancellationToken cancellationToken, string? marketplaceBaseUrl = null)
        => SendAuthorizedAsync<object?, ServiceCategoryResponse>(
            HttpMethod.Post,
            isActive ? $"/api/marketplace/admin/categories/{categoryId}/activate" : $"/api/marketplace/admin/categories/{categoryId}/deactivate",
            accessToken,
            null,
            ResolveMarketplaceBaseUrl(marketplaceBaseUrl),
            cancellationToken);

    public Task<Result<IReadOnlyList<ProviderOfferingSummaryResponse>>> ListCurrentProviderOfferingsAsync(string accessToken, CancellationToken cancellationToken, string? marketplaceBaseUrl = null)
        => SendAuthorizedAsync<object?, IReadOnlyList<ProviderOfferingSummaryResponse>>(
            HttpMethod.Get,
            "/api/marketplace/me/offerings",
            accessToken,
            null,
            ResolveMarketplaceBaseUrl(marketplaceBaseUrl),
            cancellationToken);

    public Task<Result<ProviderOfferingSummaryResponse>> CreateProviderOfferingAsync(string accessToken, UpsertServiceOfferingRequest request, CancellationToken cancellationToken, string? marketplaceBaseUrl = null)
        => SendAuthorizedAsync<UpsertServiceOfferingRequest, ProviderOfferingSummaryResponse>(
            HttpMethod.Post,
            "/api/marketplace/me/offerings",
            accessToken,
            request,
            ResolveMarketplaceBaseUrl(marketplaceBaseUrl),
            cancellationToken);

    public Task<Result<ProviderOfferingSummaryResponse>> UpdateProviderOfferingAsync(string accessToken, string offeringId, UpsertServiceOfferingRequest request, CancellationToken cancellationToken, string? marketplaceBaseUrl = null)
        => SendAuthorizedAsync<UpsertServiceOfferingRequest, ProviderOfferingSummaryResponse>(
            HttpMethod.Put,
            $"/api/marketplace/me/offerings/{offeringId}",
            accessToken,
            request,
            ResolveMarketplaceBaseUrl(marketplaceBaseUrl),
            cancellationToken);

    public Task<Result<ProviderOfferingSummaryResponse>> ChangeProviderOfferingStatusAsync(string accessToken, string offeringId, ChangeServiceOfferingStatusRequest request, CancellationToken cancellationToken, string? marketplaceBaseUrl = null)
        => SendAuthorizedAsync<ChangeServiceOfferingStatusRequest, ProviderOfferingSummaryResponse>(
            HttpMethod.Post,
            $"/api/marketplace/me/offerings/{offeringId}/status",
            accessToken,
            request,
            ResolveMarketplaceBaseUrl(marketplaceBaseUrl),
            cancellationToken);

    public Task<Result<SearchServiceOfferingsResponse>> SearchMarketplaceOfferingsAsync(SearchServiceOfferingsRequest request, CancellationToken cancellationToken, string? marketplaceBaseUrl = null)
        => GetAsync<SearchServiceOfferingsResponse>(
            ResolveMarketplaceBaseUrl(marketplaceBaseUrl),
            $"/api/marketplace/offerings/search{BuildQueryString(request)}",
            cancellationToken);

    public Task<Result<MarketplaceProviderPublicProfileResponse>> GetMarketplaceProviderPublicProfileAsync(string publicSlug, CancellationToken cancellationToken, string? marketplaceBaseUrl = null)
        => GetAsync<MarketplaceProviderPublicProfileResponse>(
            ResolveMarketplaceBaseUrl(marketplaceBaseUrl),
            $"/api/marketplace/providers/{publicSlug}",
            cancellationToken);

    public Task<Result<IReadOnlyList<QuoteRequestSummaryResponse>>> ListCustomerQuoteRequestsAsync(string accessToken, CancellationToken cancellationToken, string? marketplaceBaseUrl = null)
        => SendAuthorizedAsync<object?, IReadOnlyList<QuoteRequestSummaryResponse>>(
            HttpMethod.Get,
            "/api/marketplace/me/quote-requests",
            accessToken,
            null,
            ResolveMarketplaceBaseUrl(marketplaceBaseUrl),
            cancellationToken);

    public Task<Result<QuoteRequestSummaryResponse>> CreateCustomerQuoteRequestAsync(string accessToken, CreateQuoteRequestRequest request, CancellationToken cancellationToken, string? marketplaceBaseUrl = null)
        => SendAuthorizedAsync<CreateQuoteRequestRequest, QuoteRequestSummaryResponse>(
            HttpMethod.Post,
            "/api/marketplace/me/quote-requests",
            accessToken,
            request,
            ResolveMarketplaceBaseUrl(marketplaceBaseUrl),
            cancellationToken);

    public Task<Result<QuoteRequestSummaryResponse>> CancelCustomerQuoteRequestAsync(string accessToken, string quoteRequestId, CancellationToken cancellationToken, string? marketplaceBaseUrl = null)
        => SendAuthorizedAsync<object?, QuoteRequestSummaryResponse>(
            HttpMethod.Post,
            $"/api/marketplace/me/quote-requests/{quoteRequestId}/cancel",
            accessToken,
            null,
            ResolveMarketplaceBaseUrl(marketplaceBaseUrl),
            cancellationToken);

    public Task<Result<QuoteComparisonResponse>> GetCustomerQuoteComparisonAsync(string accessToken, string quoteRequestId, CancellationToken cancellationToken, string? marketplaceBaseUrl = null)
        => SendAuthorizedAsync<object?, QuoteComparisonResponse>(
            HttpMethod.Get,
            $"/api/marketplace/me/quote-requests/{quoteRequestId}/comparison",
            accessToken,
            null,
            ResolveMarketplaceBaseUrl(marketplaceBaseUrl),
            cancellationToken);

    public Task<Result<QuoteComparisonResponse>> AcceptCustomerQuoteAsync(string accessToken, string quoteRequestId, AcceptQuoteRequest request, CancellationToken cancellationToken, string? marketplaceBaseUrl = null)
        => SendAuthorizedAsync<AcceptQuoteRequest, QuoteComparisonResponse>(
            HttpMethod.Post,
            $"/api/marketplace/me/quote-requests/{quoteRequestId}/accept",
            accessToken,
            request,
            ResolveMarketplaceBaseUrl(marketplaceBaseUrl),
            cancellationToken);

    public Task<Result<IReadOnlyList<ProviderQuoteInboxItemResponse>>> ListProviderQuoteInboxAsync(string accessToken, CancellationToken cancellationToken, string? marketplaceBaseUrl = null)
        => SendAuthorizedAsync<object?, IReadOnlyList<ProviderQuoteInboxItemResponse>>(
            HttpMethod.Get,
            "/api/marketplace/me/quote-inbox",
            accessToken,
            null,
            ResolveMarketplaceBaseUrl(marketplaceBaseUrl),
            cancellationToken);

    public Task<Result<QuoteComparisonItemResponse>> SubmitProviderQuoteAsync(string accessToken, string quoteRequestId, SubmitProviderQuoteRequest request, CancellationToken cancellationToken, string? marketplaceBaseUrl = null)
        => SendAuthorizedAsync<SubmitProviderQuoteRequest, QuoteComparisonItemResponse>(
            HttpMethod.Post,
            $"/api/marketplace/me/quote-inbox/{quoteRequestId}/quotes",
            accessToken,
            request,
            ResolveMarketplaceBaseUrl(marketplaceBaseUrl),
            cancellationToken);

    public Task<Result<ConversationThreadResponse>> EnsureConversationThreadAsync(string accessToken, EnsureConversationThreadRequest request, CancellationToken cancellationToken, string? messagingBaseUrl = null)
        => SendAuthorizedAsync<EnsureConversationThreadRequest, ConversationThreadResponse>(
            HttpMethod.Post,
            "/api/messaging/conversations/ensure",
            accessToken,
            request,
            ResolveMessagingBaseUrl(messagingBaseUrl),
            cancellationToken);

    public Task<Result<ConversationThreadResponse>> GetConversationThreadByContextAsync(string accessToken, string relatedEntityType, string relatedEntityId, CancellationToken cancellationToken, string? messagingBaseUrl = null)
        => SendAuthorizedAsync<object?, ConversationThreadResponse>(
            HttpMethod.Get,
            $"/api/messaging/conversations/by-context?relatedEntityType={Uri.EscapeDataString(relatedEntityType)}&relatedEntityId={Uri.EscapeDataString(relatedEntityId)}",
            accessToken,
            null,
            ResolveMessagingBaseUrl(messagingBaseUrl),
            cancellationToken);

    public Task<Result<IReadOnlyList<ConversationMessageResponse>>> ListConversationMessagesAsync(string accessToken, string threadId, int take, CancellationToken cancellationToken, string? messagingBaseUrl = null)
        => SendAuthorizedAsync<object?, IReadOnlyList<ConversationMessageResponse>>(
            HttpMethod.Get,
            $"/api/messaging/conversations/{threadId}/messages?take={take}",
            accessToken,
            null,
            ResolveMessagingBaseUrl(messagingBaseUrl),
            cancellationToken);

    public Task<Result<ConversationMessageResponse>> SendConversationMessageAsync(string accessToken, string threadId, SendConversationMessageRequest request, CancellationToken cancellationToken, string? messagingBaseUrl = null)
        => SendAuthorizedAsync<SendConversationMessageRequest, ConversationMessageResponse>(
            HttpMethod.Post,
            $"/api/messaging/conversations/{threadId}/messages",
            accessToken,
            request,
            ResolveMessagingBaseUrl(messagingBaseUrl),
            cancellationToken);

    public string GetConfiguredIdentityBaseUrl() => ResolveIdentityBaseUrl(null);
    public string GetConfiguredPartiesBaseUrl() => ResolvePartiesBaseUrl(null);
    public string GetConfiguredMarketplaceBaseUrl() => ResolveMarketplaceBaseUrl(null);
    public string GetConfiguredMessagingBaseUrl() => ResolveMessagingBaseUrl(null);

    public static string CreateIdempotencyKey(string prefix)
    {
        var randomBytes = RandomNumberGenerator.GetBytes(12);
        return $"{prefix}-{Convert.ToHexString(randomBytes).ToLowerInvariant()}";
    }

    private async Task<Result<TResponse>> SendAuthorizedAsync<TRequest, TResponse>(HttpMethod method, string path, string accessToken, TRequest? payload, string baseUrl, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, Combine(baseUrl, path));
        if (payload is not null)
        {
            request.Content = JsonContent.Create(payload, options: SerializerOptions);
        }

        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        return await ReadResponseAsync<TResponse>(response, cancellationToken);
    }

    private async Task<Result<TResponse>> GetAsync<TResponse>(string baseUrl, string path, CancellationToken cancellationToken)
    {
        using var response = await httpClient.GetAsync(Combine(baseUrl, path), cancellationToken);
        return await ReadResponseAsync<TResponse>(response, cancellationToken);
    }

    private async Task<Result<TResponse>> PostAsync<TRequest, TResponse>(string baseUrl, string path, TRequest payload, CancellationToken cancellationToken, bool treatNoContentAsSuccess = false)
    {
        using var response = await httpClient.PostAsJsonAsync(Combine(baseUrl, path), payload, SerializerOptions, cancellationToken);
        return await ReadResponseAsync<TResponse>(response, cancellationToken, treatNoContentAsSuccess);
    }

    private async Task<Result<TResponse>> ReadResponseAsync<TResponse>(HttpResponseMessage response, CancellationToken cancellationToken, bool treatNoContentAsSuccess = false)
    {
        if (response.IsSuccessStatusCode)
        {
            if (treatNoContentAsSuccess && response.StatusCode == System.Net.HttpStatusCode.NoContent)
            {
                return Result<TResponse>.Success((TResponse)(object)new EmptyApiResponse());
            }

            var payload = await response.Content.ReadFromJsonAsync<TResponse>(SerializerOptions, cancellationToken);
            if (payload is null)
            {
                return Result<TResponse>.Failure(new Error("app.auth.invalid_response", "The service returned an unexpected response."));
            }

            return Result<TResponse>.Success(payload);
        }

        var error = await TryReadErrorAsync(response, cancellationToken);
        return Result<TResponse>.Failure(error);
    }

    private static async Task<Error> TryReadErrorAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            var payload = await response.Content.ReadFromJsonAsync<ApiErrorEnvelope>(SerializerOptions, cancellationToken);
            if (payload?.Error is not null)
            {
                return new Error(payload.Error.Code, payload.Error.Message);
            }
        }
        catch
        {
        }

        return new Error($"http.{(int)response.StatusCode}", $"The request failed with status {(int)response.StatusCode}.");
    }

    private static AppAuthSession BuildSession(CurrentUserProfileResponse profile, AccessSessionResponse access)
        => new(
            new AppAuthenticatedUser(
                profile.UserId,
                profile.Email,
                profile.DisplayName,
                access.User.Roles,
                access.User.Permissions,
                access.User.EmailVerified,
                profile.CustomerProfileId,
                profile.ProviderProfileId,
                profile.PublicSlug,
                profile.PublicDisplayName,
                profile.IsProviderVisible),
            access.AccessToken,
            access.RefreshToken,
            access.AccessTokenExpiresUtc,
            access.RefreshTokenExpiresUtc);

    private string ResolveIdentityBaseUrl(string? overrideBaseUrl)
        => string.IsNullOrWhiteSpace(overrideBaseUrl) ? Normalize(endpointOptions.Value.IdentityBaseUrl) : Normalize(overrideBaseUrl);

    private string ResolvePartiesBaseUrl(string? overrideBaseUrl)
        => string.IsNullOrWhiteSpace(overrideBaseUrl) ? Normalize(endpointOptions.Value.PartiesBaseUrl) : Normalize(overrideBaseUrl);

    private string ResolveMarketplaceBaseUrl(string? overrideBaseUrl)
        => string.IsNullOrWhiteSpace(overrideBaseUrl) ? Normalize(endpointOptions.Value.MarketplaceBaseUrl) : Normalize(overrideBaseUrl);

    private string ResolveMessagingBaseUrl(string? overrideBaseUrl)
        => string.IsNullOrWhiteSpace(overrideBaseUrl) ? Normalize(endpointOptions.Value.MessagingBaseUrl) : Normalize(overrideBaseUrl);

    private static string Normalize(string value) => value.Trim().TrimEnd('/');
    private static string Combine(string baseUrl, string path) => $"{Normalize(baseUrl)}{path}";

    private static string BuildQueryString(SearchServiceOfferingsRequest request)
    {
        var parameters = new List<string>();

        Add("query", request.Query);
        Add("categorySlug", request.CategorySlug);
        Add("coverageZoneCode", request.CoverageZoneCode);
        Add("minimumPrice", request.MinimumPrice?.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Add("maximumPrice", request.MaximumPrice?.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Add("availabilityDayOfWeek", request.AvailabilityDayOfWeek?.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Add("minimumRating", request.MinimumRating?.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Add("verifiedOnly", request.VerifiedOnly ? "true" : null);
        Add("instantBookOnly", request.InstantBookOnly ? "true" : null);
        Add("sortBy", request.SortBy);
        Add("skip", request.Skip.ToString(System.Globalization.CultureInfo.InvariantCulture));
        Add("take", request.Take.ToString(System.Globalization.CultureInfo.InvariantCulture));

        return parameters.Count == 0 ? string.Empty : $"?{string.Join("&", parameters)}";

        void Add(string key, string? value)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                parameters.Add($"{Uri.EscapeDataString(key)}={Uri.EscapeDataString(value)}");
            }
        }
    }

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private sealed record ApiErrorEnvelope(ApiErrorBody? Error);
    private sealed record ApiErrorBody(string Code, string Message);
    private sealed record EmptyApiResponse;
}
