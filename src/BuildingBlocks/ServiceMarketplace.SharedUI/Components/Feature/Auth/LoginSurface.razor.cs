using Microsoft.AspNetCore.Components;

namespace ServiceMarketplace.SharedUI.Components.Feature.Auth;

public partial class LoginSurface : ComponentBase
{
    [Parameter, EditorRequired] public string Title { get; set; } = string.Empty;
    [Parameter] public string? Description { get; set; }
    [Parameter] public string PanelTitle { get; set; } = "Sign in";
    [Parameter] public string? PanelDescription { get; set; }
    [Parameter] public string? Message { get; set; }
    [Parameter] public RenderFragment? ChildContent { get; set; }
    [Parameter] public RenderFragment? FooterContent { get; set; }
}
