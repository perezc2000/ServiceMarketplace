using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using ServiceMarketplace.AppFoundation.Auth;
using ServiceMarketplace.Contracts.Messaging;
using ServiceMarketplace.Contracts.Marketplace;
using ServiceMarketplace.SharedUI.Components.Feature.Marketplace;
using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.Web.Professional.Components.Pages;

public partial class QuoteInbox
{
    [Inject] private AppAuthApiClient AuthApiClient { get; set; } = default!;
    [CascadingParameter] private Task<AuthenticationState> AuthenticationStateTask { get; set; } = default!;

    protected bool IsLoaded { get; private set; }
    protected bool IsBusy { get; private set; }
    protected string? ErrorMessage { get; private set; }
    protected string? StatusMessage { get; private set; }
    protected string? ConversationErrorMessage { get; private set; }
    protected string SelectedQuoteRequestId { get; private set; } = string.Empty;
    protected ProviderQuoteResponseEditorModel Editor { get; } = new();
    protected ConversationComposerModel Conversation { get; } = new();
    protected List<ProviderQuoteInboxItemResponse> Requests { get; } = [];
    protected List<ConversationMessageResponse> Messages { get; } = [];
    protected ConversationThreadResponse? Thread { get; private set; }

    protected override async Task OnInitializedAsync()
    {
        ResetEditor();
        await LoadAsync();
    }

    protected Task SelectRequestAsync(string quoteRequestId)
    {
        SelectedQuoteRequestId = quoteRequestId;
        StatusMessage = "Quote request loaded into the response editor.";
        return Task.CompletedTask;
    }

    protected async Task SubmitQuoteAsync(ProviderQuoteSubmissionActionRequest request)
    {
        await ExecuteAsync(async accessToken =>
        {
            var requestResult = BuildQuoteRequest();
            if (requestResult.IsFailure)
            {
                ErrorMessage = requestResult.Error!.Message;
                return;
            }

            var result = await AuthApiClient.SubmitProviderQuoteAsync(accessToken, request.QuoteRequestId, requestResult.Value!, CancellationToken.None);
            if (result.IsFailure)
            {
                ErrorMessage = result.Error!.Message;
                return;
            }

            StatusMessage = "Provider quote submitted.";
            ResetEditor();
            await LoadInboxAsync(accessToken);
        });
    }

    protected async Task OpenConversationAsync(ProviderQuoteInboxItemResponse request)
    {
        await ExecuteAsync(async accessToken =>
        {
            var currentUserId = await GetCurrentUserIdAsync();
            var providerProfileId = await GetProviderProfileIdAsync();
            if (string.IsNullOrWhiteSpace(currentUserId) || string.IsNullOrWhiteSpace(providerProfileId))
            {
                ConversationErrorMessage = "The current provider context could not be resolved for conversation access.";
                return;
            }

            var relatedEntityId = $"{request.QuoteRequestId}:{providerProfileId}";
            var ensureResult = await AuthApiClient.EnsureConversationThreadAsync(
                accessToken,
                new EnsureConversationThreadRequest("quote-request-provider", relatedEntityId, [currentUserId, request.CustomerUserId]),
                CancellationToken.None);

            if (ensureResult.IsFailure)
            {
                ConversationErrorMessage = ensureResult.Error!.Message;
                return;
            }

            Thread = ensureResult.Value!;
            SelectedQuoteRequestId = request.QuoteRequestId;
            await LoadMessagesAsync(accessToken);
        });
    }

    protected async Task SendMessageAsync()
    {
        await ExecuteAsync(async accessToken =>
        {
            if (Thread is null)
            {
                ConversationErrorMessage = "Open a conversation before sending a message.";
                return;
            }

            var result = await AuthApiClient.SendConversationMessageAsync(
                accessToken,
                Thread.ThreadId,
                new SendConversationMessageRequest(Conversation.Body, AppAuthApiClient.CreateIdempotencyKey("quote-message")),
                CancellationToken.None);

            if (result.IsFailure)
            {
                ConversationErrorMessage = result.Error!.Message;
                return;
            }

            Conversation.Body = string.Empty;
            await LoadMessagesAsync(accessToken);
        });
    }

    private async Task LoadAsync()
    {
        var accessToken = await GetAccessTokenAsync();
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            ErrorMessage = "This page requires an authenticated professional session.";
            IsLoaded = true;
            return;
        }

        await LoadInboxAsync(accessToken);
        IsLoaded = true;
    }

    private async Task LoadInboxAsync(string accessToken)
    {
        var result = await AuthApiClient.ListProviderQuoteInboxAsync(accessToken, CancellationToken.None);
        if (result.IsFailure)
        {
            ErrorMessage = result.Error!.Message;
            return;
        }

        Requests.Clear();
        Requests.AddRange(result.Value!);
    }

    private async Task LoadMessagesAsync(string accessToken)
    {
        if (Thread is null)
        {
            return;
        }

        var result = await AuthApiClient.ListConversationMessagesAsync(accessToken, Thread.ThreadId, 50, CancellationToken.None);
        if (result.IsFailure)
        {
            ConversationErrorMessage = result.Error!.Message;
            return;
        }

        Messages.Clear();
        Messages.AddRange(result.Value!);
        ConversationErrorMessage = null;
    }

    private async Task ExecuteAsync(Func<string, Task> operation)
    {
        IsBusy = true;
        ErrorMessage = null;
        ConversationErrorMessage = null;

        var accessToken = await GetAccessTokenAsync();
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            ErrorMessage = "This page requires an authenticated professional session.";
            IsBusy = false;
            return;
        }

        await operation(accessToken);
        IsBusy = false;
    }

    private Result<SubmitProviderQuoteRequest> BuildQuoteRequest()
    {
        if (!DateTime.TryParse(Editor.TimelineStartsAtUtcText, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var startsAtUtc)
            || !DateTime.TryParse(Editor.TimelineEndsAtUtcText, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var endsAtUtc)
            || !decimal.TryParse(Editor.PriceEstimateText, NumberStyles.Number, CultureInfo.InvariantCulture, out var priceEstimate))
        {
            return Result<SubmitProviderQuoteRequest>.Failure(new ServiceMarketplace.SharedKernel.Results.Error("app.provider_quote.invalid", "Provider quotes require valid price and UTC timeline values."));
        }

        return Result<SubmitProviderQuoteRequest>.Success(new SubmitProviderQuoteRequest(
            priceEstimate,
            Editor.Currency,
            DateTime.SpecifyKind(startsAtUtc, DateTimeKind.Utc),
            DateTime.SpecifyKind(endsAtUtc, DateTimeKind.Utc),
            Editor.Notes,
            Editor.VisitRequired,
            AppAuthApiClient.CreateIdempotencyKey("provider-quote")));
    }

    private void ResetEditor()
    {
        var now = DateTime.UtcNow;
        Editor.PriceEstimateText = string.Empty;
        Editor.Currency = "USD";
        Editor.TimelineStartsAtUtcText = now.AddDays(1).ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
        Editor.TimelineEndsAtUtcText = now.AddDays(1).AddHours(2).ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
        Editor.Notes = string.Empty;
        Editor.VisitRequired = false;
    }

    private async Task<string?> GetAccessTokenAsync()
    {
        var authState = await AuthenticationStateTask;
        return authState.User.FindFirst("sm_access_token")?.Value ?? authState.User.FindFirst(ClaimTypes.Hash)?.Value;
    }

    private async Task<string?> GetCurrentUserIdAsync()
    {
        var authState = await AuthenticationStateTask;
        return authState.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    }

    private async Task<string?> GetProviderProfileIdAsync()
    {
        var authState = await AuthenticationStateTask;
        return authState.User.FindFirst("sm_provider_profile_id")?.Value;
    }
}
