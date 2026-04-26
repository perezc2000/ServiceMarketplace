using Microsoft.AspNetCore.Components;
using ServiceMarketplace.Contracts.Marketplace;
using ServiceMarketplace.SharedUI.Components.Feedback;
using ServiceMarketplace.SharedUI.Components.Inputs;
using ServiceMarketplace.SharedUI.Components.Primitives;

namespace ServiceMarketplace.SharedUI.Components.Feature.Marketplace;

public partial class CustomerQuoteRequestWorkspace : ComponentBase
{
    [Parameter] public bool IsLoaded { get; set; }
    [Parameter] public bool IsBusy { get; set; }
    [Parameter] public string? ErrorMessage { get; set; }
    [Parameter] public string? StatusMessage { get; set; }
    [Parameter] public string Title { get; set; } = "Quote requests";
    [Parameter] public string Description { get; set; } = "Create scoped quote requests for services that need provider review before booking.";
    [Parameter, EditorRequired] public CustomerQuoteRequestEditorModel Editor { get; set; } = new();
    [Parameter] public IReadOnlyList<ServiceCategoryResponse> Categories { get; set; } = Array.Empty<ServiceCategoryResponse>();
    [Parameter] public IReadOnlyList<QuoteRequestSummaryResponse> QuoteRequests { get; set; } = Array.Empty<QuoteRequestSummaryResponse>();
    [Parameter] public EventCallback OnSubmit { get; set; }
    [Parameter] public EventCallback<string> OnOpenComparison { get; set; }
    [Parameter] public EventCallback<string> OnCancelRequest { get; set; }

    internal IReadOnlyList<SelectInputOption> CategoryOptions
        => Categories.Select(category => new SelectInputOption(category.Id, category.Name)).ToArray();

    internal IReadOnlyList<SelectInputOption> UrgencyOptions { get; } =
    [
        new("Standard", "Standard"),
        new("Soon", "Soon"),
        new("Urgent", "Urgent")
    ];

    internal void SetCategory(string value) => Editor.CategoryId = value;
    internal void SetOfferingId(string value) => Editor.OfferingId = value;
    internal void SetCoverageZoneCode(string value) => Editor.CoverageZoneCode = value;
    internal void SetPreferredStartsAtUtcText(string value) => Editor.PreferredStartsAtUtcText = value;
    internal void SetPreferredEndsAtUtcText(string value) => Editor.PreferredEndsAtUtcText = value;
    internal void SetUrgency(string value) => Editor.Urgency = value;
    internal void SetBudgetMinText(string value) => Editor.BudgetMinText = value;
    internal void SetBudgetMaxText(string value) => Editor.BudgetMaxText = value;
    internal void SetCurrency(string value) => Editor.Currency = value;
    internal void SetRequestedProviderIdsCsv(string value) => Editor.RequestedProviderIdsCsv = value;
    internal void SetAttachmentStorageKeysCsv(string value) => Editor.AttachmentStorageKeysCsv = value;
    internal void SetDescription(string value) => Editor.Description = value;

    internal StatusBadgeTone MapRequestTone(string status)
        => status switch
        {
            "CustomerAccepted" => StatusBadgeTone.Success,
            "ProviderResponded" => StatusBadgeTone.Info,
            "Cancelled" => StatusBadgeTone.Warning,
            "Expired" => StatusBadgeTone.Danger,
            _ => StatusBadgeTone.Neutral
        };

    internal bool CanCancel(string status)
        => status is not ("CustomerAccepted" or "Cancelled" or "Expired");

    internal Task TriggerSubmitAsync() => OnSubmit.InvokeAsync();
    internal Task TriggerOpenComparisonAsync(string quoteRequestId) => OnOpenComparison.InvokeAsync(quoteRequestId);
    internal Task TriggerCancelRequestAsync(string quoteRequestId) => OnCancelRequest.InvokeAsync(quoteRequestId);
}
