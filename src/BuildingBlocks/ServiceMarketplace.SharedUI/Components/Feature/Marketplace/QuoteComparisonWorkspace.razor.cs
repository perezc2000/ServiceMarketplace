using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ServiceMarketplace.Contracts.Messaging;
using ServiceMarketplace.Contracts.Marketplace;
using ServiceMarketplace.SharedUI.Components.Feature.Booking;
using ServiceMarketplace.SharedUI.Components.Feature.Quote;
using ServiceMarketplace.SharedUI.Components.Feedback;
using ServiceMarketplace.SharedUI.Components.Primitives;

namespace ServiceMarketplace.SharedUI.Components.Feature.Marketplace;

public partial class QuoteComparisonWorkspace : ComponentBase
{
    [Parameter] public bool IsLoaded { get; set; }
    [Parameter] public bool IsBusy { get; set; }
    [Parameter] public string? ErrorMessage { get; set; }
    [Parameter] public string? StatusMessage { get; set; }
    [Parameter] public string? ConversationErrorMessage { get; set; }
    [Parameter] public string Title { get; set; } = "Compare quotes";
    [Parameter] public string Description { get; set; } = "Review provider responses, compare timing and price, and accept a single quote to create a pre-booking record.";
    [Parameter] public QuoteComparisonResponse? Comparison { get; set; }
    [Parameter] public string SelectedConversationQuoteId { get; set; } = string.Empty;
    [Parameter, EditorRequired] public ConversationComposerModel Conversation { get; set; } = new();
    [Parameter] public IReadOnlyList<ConversationMessageResponse> Messages { get; set; } = Array.Empty<ConversationMessageResponse>();
    [Parameter] public EventCallback<QuoteAcceptanceActionRequest> OnAcceptQuote { get; set; }
    [Parameter] public EventCallback<QuoteConversationRequest> OnOpenConversation { get; set; }
    [Parameter] public EventCallback OnSendMessage { get; set; }

    internal StatusBadgeTone RequestStatusTone
        => Comparison?.QuoteRequest.Status switch
        {
            "CustomerAccepted" => StatusBadgeTone.Success,
            "ProviderResponded" => StatusBadgeTone.Info,
            "Cancelled" => StatusBadgeTone.Warning,
            "Expired" => StatusBadgeTone.Danger,
            _ => StatusBadgeTone.Neutral
        };

    internal string BuildQuoteSummary(QuoteComparisonItemResponse quote)
        => quote.VisitRequired
            ? $"{quote.Notes} Visit required before scheduling."
            : quote.Notes;

    internal StatusBadgeTone MapQuoteTone(string status)
        => status switch
        {
            "Accepted" => StatusBadgeTone.Success,
            "Rejected" => StatusBadgeTone.Warning,
            "Expired" => StatusBadgeTone.Danger,
            _ => StatusBadgeTone.Info
        };

    internal bool CanAcceptQuote(string quoteStatus, string requestStatus)
        => quoteStatus == "Submitted" && requestStatus is "Submitted" or "ProviderResponded";

    private Task HandleAcceptQuote(string quoteRequestId, string quoteId, MouseEventArgs _)
        => OnAcceptQuote.InvokeAsync(new QuoteAcceptanceActionRequest(quoteRequestId, quoteId));

    private Task HandleConversation(QuoteComparisonItemResponse quote, MouseEventArgs _)
        => OnOpenConversation.InvokeAsync(new QuoteConversationRequest(
            quote.ConversationEntityType,
            quote.ConversationEntityId,
            [quote.ProviderUserId]));

    internal Task TriggerAcceptQuoteAsync(string quoteRequestId, string quoteId)
        => OnAcceptQuote.InvokeAsync(new QuoteAcceptanceActionRequest(quoteRequestId, quoteId));

    internal Task TriggerOpenConversationAsync(QuoteComparisonItemResponse quote)
        => OnOpenConversation.InvokeAsync(new QuoteConversationRequest(
            quote.ConversationEntityType,
            quote.ConversationEntityId,
            [quote.ProviderUserId]));

    internal Task TriggerSendMessageAsync() => OnSendMessage.InvokeAsync();
}
