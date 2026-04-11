using Microsoft.AspNetCore.Components;
using ServiceMarketplace.SharedUI.Components.Feature.ProviderOnboarding;

namespace ServiceMarketplace.SharedUI.Components.Feature.Profile;

public partial class ProfileBasicsSection : ComponentBase
{
    [Parameter, EditorRequired] public ProviderOnboardingFormModel State { get; set; } = default!;
    [Parameter] public string Title { get; set; } = "Profile basics";
    [Parameter] public string Description { get; set; } = "Capture the main public and operational profile fields.";
}
