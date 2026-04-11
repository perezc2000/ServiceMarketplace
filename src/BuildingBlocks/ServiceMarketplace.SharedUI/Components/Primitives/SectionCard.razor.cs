using Microsoft.AspNetCore.Components;

namespace ServiceMarketplace.SharedUI.Components.Primitives;

public partial class SectionCard : ComponentBase
{
    [Parameter] public string? Title { get; set; }
    [Parameter] public string? Description { get; set; }
    [Parameter] public RenderFragment? ChildContent { get; set; }
    [Parameter] public RenderFragment? Actions { get; set; }
}
