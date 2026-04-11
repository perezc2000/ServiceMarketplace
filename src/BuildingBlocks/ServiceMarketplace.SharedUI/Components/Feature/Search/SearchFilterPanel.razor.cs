using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace ServiceMarketplace.SharedUI.Components.Feature.Search;

public partial class SearchFilterPanel : ComponentBase
{
    [Parameter] public string Title { get; set; } = "Search filters";
    [Parameter] public string Description { get; set; } = "Refine provider discovery without embedding search logic in the UI layer.";
    [Parameter] public string Query { get; set; } = string.Empty;
    [Parameter] public EventCallback<string> QueryChanged { get; set; }
    [Parameter] public string Category { get; set; } = string.Empty;
    [Parameter] public EventCallback<string> CategoryChanged { get; set; }
    [Parameter] public string CoverageZone { get; set; } = string.Empty;
    [Parameter] public EventCallback<string> CoverageZoneChanged { get; set; }
    [Parameter] public string PrimaryActionText { get; set; } = "Apply filters";
    [Parameter] public string SecondaryActionText { get; set; } = "Reset";
    [Parameter] public EventCallback OnApply { get; set; }
    [Parameter] public EventCallback OnReset { get; set; }

    private Task HandleApply(MouseEventArgs _) => OnApply.InvokeAsync();
    private Task HandleReset(MouseEventArgs _) => OnReset.InvokeAsync();

    internal Task TriggerApplyAsync() => OnApply.InvokeAsync();
    internal Task TriggerResetAsync() => OnReset.InvokeAsync();
}
