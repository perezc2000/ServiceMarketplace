using System.Security.Claims;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using ServiceMarketplace.AppFoundation.Auth;
using ServiceMarketplace.Contracts.Messaging;
using ServiceMarketplace.Contracts.Marketplace;
using ServiceMarketplace.SharedUI.Components.Feature.Marketplace;

namespace ServiceMarketplace.Web.Customer.Components.Pages;

public partial class QuoteComparison
{
    [Inject] private AppAuthApiClient AuthApiClient { get; set; } = default!;
    [CascadingParameter] private Task<AuthenticationState> AuthenticationStateTask { get; set; } = default!;
    [Parameter] public string QuoteRequestId { get; set; } = string.Empty;

    protected bool IsLoaded { get; private set; }
    protected bool IsBusy { get; private set; }
    protected string? ErrorMessage { get; private set; }
    protected string? StatusMessage { get; private set; }
    protected string? ConversationErrorMessage { get; private set; }
    protected string SelectedConversationQuoteId { get; private set; } = string.Empty;
    protected QuoteComparisonResponse? Comparison { get; private set; }
    protected ConversationThreadResponse? Thread { get; private set; }
    protected ConversationComposerModel Conversation { get; } = new();
    protected List<ConversationMessageResponse> Messages { get; } = [];

    protected override async Task OnParametersSetAsync() => await LoadAsync();

    protected async Task AcceptAsync(QuoteAcceptanceActionRequest request)
    {
        await ExecuteAsync(async accessToken =>
        {
            var result = await AuthApiClient.AcceptCustomerQuoteAsync(
                accessToken,
                request.QuoteRequestId,
                new AcceptQuoteRequest(request.QuoteId, AppAuthApiClient.CreateIdempotencyKey("quote-accept")),
                CancellationToken.None);

            if (result.IsFailure)
            {
                ErrorMessage = result.Error!.Message;
                return;
            }

            Comparison = result.Value!;
            StatusMessage = "Quote accepted and converted into a pre-booking record.";
        });
    }

    protected async Task OpenConversationAsync(QuoteConversationRequest request)
    {
        await ExecuteAsync(async accessToken =>
        {
            var currentUserId = await GetCurrentUserIdAsync();
            if (string.IsNullOrWhiteSpace(currentUserId))
            {
                ConversationErrorMessage = "The current user could not be resolved for conversation access.";
                return;
            }

            var ensureResult = await AuthApiClient.EnsureConversationThreadAsync(
                accessToken,
                new EnsureConversationThreadRequest(request.RelatedEntityType, request.RelatedEntityId, [currentUserId, .. request.ParticipantIds]),
                CancellationToken.None);

            if (ensureResult.IsFailure)
            {
                ConversationErrorMessage = ensureResult.Error!.Message;
                return;
            }

            Thread = ensureResult.Value!;
            SelectedConversationQuoteId = request.RelatedEntityId;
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
        ErrorMessage = null;
        StatusMessage = null;
        ConversationErrorMessage = null;
        Comparison = null;
        Thread = null;
        Messages.Clear();
        SelectedConversationQuoteId = string.Empty;

        var accessToken = await GetAccessTokenAsync();
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            ErrorMessage = "This page requires an authenticated customer session.";
            IsLoaded = true;
            return;
        }

        var result = await AuthApiClient.GetCustomerQuoteComparisonAsync(accessToken, QuoteRequestId, CancellationToken.None);
        if (result.IsFailure)
        {
            ErrorMessage = result.Error!.Message;
            IsLoaded = true;
            return;
        }

        Comparison = result.Value!;
        StatusMessage = "Quote comparison loaded.";
        IsLoaded = true;
    }

    private async Task LoadMessagesAsync(string accessToken)
    {
        if (Thread is null)
        {
            return;
        }

        var messagesResult = await AuthApiClient.ListConversationMessagesAsync(accessToken, Thread.ThreadId, 50, CancellationToken.None);
        if (messagesResult.IsFailure)
        {
            ConversationErrorMessage = messagesResult.Error!.Message;
            return;
        }

        Messages.Clear();
        Messages.AddRange(messagesResult.Value!);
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
            ErrorMessage = "This page requires an authenticated customer session.";
            IsBusy = false;
            return;
        }

        await operation(accessToken);
        IsBusy = false;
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
}
