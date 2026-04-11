using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ServiceMarketplace.Contracts.Parties;
using ServiceMarketplace.SharedUI.Components.Primitives;

namespace ServiceMarketplace.SharedUI.Components.Feature.ProviderReview;

public partial class ProviderReviewWorkspace : ComponentBase
{
    [Parameter] public bool IsLoaded { get; set; }
    [Parameter] public bool IsBusy { get; set; }
    [Parameter] public string? ErrorMessage { get; set; }
    [Parameter] public string? StatusMessage { get; set; }
    [Parameter] public string Title { get; set; } = "Provider review queue";
    [Parameter] public string Description { get; set; } = "Review pending provider onboarding submissions, record notes, and approve, reject, or suspend providers.";
    [Parameter] public string LoadingText { get; set; } = "Loading provider review queue...";
    [Parameter] public string EmptyQueueMessage { get; set; } = "No provider submissions are waiting for review.";
    [Parameter] public string SelectionEmptyMessage { get; set; } = "Select a provider submission to inspect the onboarding package.";
    [Parameter] public bool ShowAccessMessage { get; set; }
    [Parameter] public string AccessMessage { get; set; } = "This view requires an authenticated admin session.";
    [Parameter] public IReadOnlyList<ProviderReviewQueueItemResponse> QueueItems { get; set; } = Array.Empty<ProviderReviewQueueItemResponse>();
    [Parameter] public ProviderReviewSubmissionResponse? SelectedReview { get; set; }
    [Parameter] public string ReviewNotes { get; set; } = string.Empty;
    [Parameter] public EventCallback<string> ReviewNotesChanged { get; set; }
    [Parameter] public string InternalRiskNote { get; set; } = string.Empty;
    [Parameter] public EventCallback<string> InternalRiskNoteChanged { get; set; }
    [Parameter] public EventCallback<string> OnSelectProvider { get; set; }
    [Parameter] public EventCallback<string> OnApplyAction { get; set; }

    private Task HandleAction(string action) => OnApplyAction.InvokeAsync(action);
    private Task HandleStartReview(MouseEventArgs _) => HandleAction("start_review");
    private Task HandleApprove(MouseEventArgs _) => HandleAction("approve");
    private Task HandleReject(MouseEventArgs _) => HandleAction("reject");
    private Task HandleSuspend(MouseEventArgs _) => HandleAction("suspend");
    private Task HandleAddNote(MouseEventArgs _) => HandleAction("add_note");

    private Task HandleReviewNotesChanged(ChangeEventArgs args)
        => ReviewNotesChanged.InvokeAsync(args.Value?.ToString() ?? string.Empty);

    private Task HandleInternalRiskNoteChanged(ChangeEventArgs args)
        => InternalRiskNoteChanged.InvokeAsync(args.Value?.ToString() ?? string.Empty);

    internal Task TriggerActionAsync(string action) => HandleAction(action);
    internal Task TriggerSelectProviderAsync(string providerProfileId) => OnSelectProvider.InvokeAsync(providerProfileId);
    internal Task TriggerReviewNotesChangedAsync(string reviewNotes) => ReviewNotesChanged.InvokeAsync(reviewNotes);
    internal Task TriggerInternalRiskNoteChangedAsync(string riskNote) => InternalRiskNoteChanged.InvokeAsync(riskNote);

    private static StatusBadgeTone ResolveStatusTone(string? status)
        => status?.ToLowerInvariant() switch
        {
            "approved" => StatusBadgeTone.Success,
            "rejected" or "suspended" => StatusBadgeTone.Danger,
            "underreview" or "under_review" or "start_review" => StatusBadgeTone.Warning,
            "pending" or "submitted" => StatusBadgeTone.Info,
            _ => StatusBadgeTone.Neutral
        };
}
