using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ServiceMarketplace.Contracts.Messaging;
using ServiceMarketplace.SharedUI.Components.Feedback;
using ServiceMarketplace.SharedUI.Components.Primitives;

namespace ServiceMarketplace.SharedUI.Components.Feature.Marketplace;

public partial class QuoteConversationPanel : ComponentBase
{
    [Parameter] public bool IsBusy { get; set; }
    [Parameter] public string? ErrorMessage { get; set; }
    [Parameter, EditorRequired] public ConversationComposerModel Composer { get; set; } = new();
    [Parameter] public IReadOnlyList<ConversationMessageResponse> Messages { get; set; } = Array.Empty<ConversationMessageResponse>();
    [Parameter] public EventCallback OnSend { get; set; }

    internal void SetBody(string value) => Composer.Body = value;

    internal string BuildSenderLabel(ConversationMessageResponse message)
        => string.IsNullOrWhiteSpace(message.SenderUserId) ? "Participant" : message.SenderUserId;

    private void HandleBodyChanged(ChangeEventArgs args) => SetBody(args.Value?.ToString() ?? string.Empty);
    private Task HandleSend(MouseEventArgs _) => OnSend.InvokeAsync();

    internal Task TriggerSendAsync() => OnSend.InvokeAsync();
}
