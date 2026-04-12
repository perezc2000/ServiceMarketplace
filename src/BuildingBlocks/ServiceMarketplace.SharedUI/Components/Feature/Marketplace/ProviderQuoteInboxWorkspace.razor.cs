using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ServiceMarketplace.Contracts.Messaging;
using ServiceMarketplace.Contracts.Marketplace;
using ServiceMarketplace.SharedUI.Components.Feedback;
using ServiceMarketplace.SharedUI.Components.Primitives;

namespace ServiceMarketplace.SharedUI.Components.Feature.Marketplace;

public partial class ProviderQuoteInboxWorkspace : ComponentBase
{
    [Parameter] public bool IsLoaded { get; set; }
    [Parameter] public bool IsBusy { get; set; }
    [Parameter] public string? ErrorMessage { get; set; }
    [Parameter] public string? StatusMessage { get; set; }
    [Parameter] public string? ConversationErrorMessage { get; set; }
    [Parameter] public string Title { get; set; } = "Quote inbox";
    [Parameter] public string Description { get; set; } = "Review routed quote requests, discuss scope, and submit provider responses.";
    [Parameter] public string SelectedQuoteRequestId { get; set; } = string.Empty;
    [Parameter, EditorRequired] public ProviderQuoteResponseEditorModel Editor { get; set; } = new();
    [Parameter, EditorRequired] public ConversationComposerModel Conversation { get; set; } = new();
    [Parameter] public IReadOnlyList<ProviderQuoteInboxItemResponse> Requests { get; set; } = Array.Empty<ProviderQuoteInboxItemResponse>();
    [Parameter] public IReadOnlyList<ConversationMessageResponse> Messages { get; set; } = Array.Empty<ConversationMessageResponse>();
    [Parameter] public EventCallback<string> OnSelectRequest { get; set; }
    [Parameter] public EventCallback<ProviderQuoteSubmissionActionRequest> OnSubmitQuote { get; set; }
    [Parameter] public EventCallback<ProviderQuoteInboxItemResponse> OnOpenConversation { get; set; }
    [Parameter] public EventCallback OnSendMessage { get; set; }

    internal void SetPriceEstimateText(string value) => Editor.PriceEstimateText = value;
    internal void SetCurrency(string value) => Editor.Currency = value;
    internal void SetTimelineStartsAtUtcText(string value) => Editor.TimelineStartsAtUtcText = value;
    internal void SetTimelineEndsAtUtcText(string value) => Editor.TimelineEndsAtUtcText = value;

    internal StatusBadgeTone MapRequestTone(string status)
        => status switch
        {
            "CustomerAccepted" => StatusBadgeTone.Success,
            "ProviderResponded" => StatusBadgeTone.Info,
            "Cancelled" => StatusBadgeTone.Warning,
            "Expired" => StatusBadgeTone.Danger,
            _ => StatusBadgeTone.Neutral
        };

    private void HandleVisitRequiredChanged(ChangeEventArgs args) => Editor.VisitRequired = args.Value is bool isChecked && isChecked;
    private void HandleNotesChanged(ChangeEventArgs args) => Editor.Notes = args.Value?.ToString() ?? string.Empty;
    private Task HandleSelectRequest(string quoteRequestId, MouseEventArgs _) => OnSelectRequest.InvokeAsync(quoteRequestId);
    private Task HandleSubmitQuote(MouseEventArgs _) => OnSubmitQuote.InvokeAsync(new ProviderQuoteSubmissionActionRequest(SelectedQuoteRequestId));
    private Task HandleConversation(ProviderQuoteInboxItemResponse request, MouseEventArgs _) => OnOpenConversation.InvokeAsync(request);

    internal Task TriggerSelectRequestAsync(string quoteRequestId) => OnSelectRequest.InvokeAsync(quoteRequestId);
    internal Task TriggerSubmitQuoteAsync(string quoteRequestId) => OnSubmitQuote.InvokeAsync(new ProviderQuoteSubmissionActionRequest(quoteRequestId));
    internal Task TriggerOpenConversationAsync(ProviderQuoteInboxItemResponse request) => OnOpenConversation.InvokeAsync(request);
    internal Task TriggerSendMessageAsync() => OnSendMessage.InvokeAsync();
}
