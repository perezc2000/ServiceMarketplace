using Microsoft.AspNetCore.Components;
using ServiceMarketplace.SharedUI.Components.Feature.ProviderOnboarding;
using ServiceMarketplace.SharedUI.Components.Inputs;

namespace ServiceMarketplace.SharedUI.Components.Feature.Profile;

public partial class ProfileBasicsSection : ComponentBase
{
    internal IReadOnlyList<SelectInputOption> PayoutReadinessOptions { get; } =
    [
        new("NotReady", "Not ready"),
        new("PendingRequirements", "Pending requirements"),
        new("Ready", "Ready"),
        new("Restricted", "Restricted")
    ];

    [Parameter, EditorRequired] public ProviderOnboardingFormModel State { get; set; } = default!;
    [Parameter] public string Title { get; set; } = "Profile basics";
    [Parameter] public string Description { get; set; } = "Capture the main public and operational profile fields.";
}
