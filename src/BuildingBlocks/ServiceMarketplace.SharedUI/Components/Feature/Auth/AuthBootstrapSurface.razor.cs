using Microsoft.AspNetCore.Components;

namespace ServiceMarketplace.SharedUI.Components.Feature.Auth;

public partial class AuthBootstrapSurface : ComponentBase
{
    [Parameter] public string Title { get; set; } = "Preparing your workspace";
    [Parameter] public string? Description { get; set; } = "Resolving your session and the correct surface before the shell continues.";
    [Parameter] public string PanelTitle { get; set; } = "Authentication";
    [Parameter] public string? PanelDescription { get; set; } = "This prevents incorrect shell flicker and protected UI leakage.";
    [Parameter] public bool IsLoading { get; set; } = true;
    [Parameter] public string LoadingText { get; set; } = "Preparing your workspace...";
    [Parameter] public string? ErrorMessage { get; set; }
    [Parameter] public string? StatusMessage { get; set; }
}
