using Microsoft.AspNetCore.Components;

namespace ServiceMarketplace.SharedUI.Components.Feedback;

public partial class UiStatePanel : ComponentBase
{
    [Parameter] public bool IsLoading { get; set; }
    [Parameter] public string LoadingText { get; set; } = "Loading...";
    [Parameter] public string? ErrorMessage { get; set; }
    [Parameter] public string? StatusMessage { get; set; }
    [Parameter] public bool IsEmpty { get; set; }
    [Parameter] public string EmptyMessage { get; set; } = "Nothing to show yet.";
}
