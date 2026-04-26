using Microsoft.AspNetCore.Components;
using ServiceMarketplace.Contracts.Parties;
using ServiceMarketplace.SharedUI.Components.Inputs;
using ServiceMarketplace.SharedUI.Components.Primitives;

namespace ServiceMarketplace.SharedUI.Components.Feature.ProviderOnboarding;

public partial class ProviderOnboardingEditor : ComponentBase
{
    private static readonly IReadOnlyList<string> Days = Enum.GetNames<DayOfWeek>();

    [Parameter, EditorRequired] public ProviderOnboardingFormModel State { get; set; } = default!;
    [Parameter] public bool IsLoaded { get; set; }
    [Parameter] public bool IsBusy { get; set; }
    [Parameter] public string? ErrorMessage { get; set; }
    [Parameter] public string? StatusMessage { get; set; }
    [Parameter] public string Title { get; set; } = "Provider onboarding";
    [Parameter] public string Description { get; set; } = "Complete the provider profile, attach document metadata, and submit the record for review.";
    [Parameter] public string LoadingText { get; set; } = "Loading onboarding details...";
    [Parameter] public string OnboardingStatus { get; set; } = "Draft";
    [Parameter] public string VerificationStatus { get; set; } = "Pending";
    [Parameter] public IReadOnlyList<string> TrustBadges { get; set; } = Array.Empty<string>();
    [Parameter] public IReadOnlyList<ProviderDocumentResponse> Documents { get; set; } = Array.Empty<ProviderDocumentResponse>();
    [Parameter] public bool ShowAccessMessage { get; set; }
    [Parameter] public string AccessMessage { get; set; } = "This view requires an authenticated professional session.";
    [Parameter] public EventCallback OnSave { get; set; }
    [Parameter] public EventCallback OnSubmit { get; set; }
    [Parameter] public EventCallback OnUploadDocument { get; set; }

    protected IReadOnlyList<string> DayNames => Days;
    protected IReadOnlyList<SelectInputOption> DayOptions => DayNames.Select(day => new SelectInputOption(day, day)).ToArray();
    protected IReadOnlyList<SelectInputOption> DocumentTypeOptions { get; } =
    [
        new("Identity", "Identity"),
        new("License", "License"),
        new("Certification", "Certification"),
        new("AddressProof", "Address proof"),
        new("BankOrPayout", "Bank or payout")
    ];

    internal Task TriggerSaveAsync() => OnSave.InvokeAsync();
    internal Task TriggerSubmitAsync() => OnSubmit.InvokeAsync();
    internal Task TriggerUploadDocumentAsync() => OnUploadDocument.InvokeAsync();

    private static StatusBadgeTone ResolveStatusTone(string? status)
        => status?.ToLowerInvariant() switch
        {
            "approved" or "ready" or "published" => StatusBadgeTone.Success,
            "rejected" or "suspended" or "restricted" => StatusBadgeTone.Danger,
            "underreview" or "under_review" or "pendingrequirements" => StatusBadgeTone.Warning,
            "submitted" or "pending" => StatusBadgeTone.Info,
            _ => StatusBadgeTone.Neutral
        };
}
