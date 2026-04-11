using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ServiceMarketplace.SharedUI.Theme;

namespace ServiceMarketplace.SharedUI.Components.Dialogs;

public partial class ConfirmActionDialog : ComponentBase
{
    [Parameter] public bool Visible { get; set; }
    [Parameter, EditorRequired] public string Title { get; set; } = string.Empty;
    [Parameter, EditorRequired] public string Message { get; set; } = string.Empty;
    [Parameter] public string ConfirmText { get; set; } = "Confirm";
    [Parameter] public string CancelText { get; set; } = "Cancel";
    [Parameter] public EventCallback OnConfirm { get; set; }
    [Parameter] public EventCallback OnCancel { get; set; }

    protected string DialogWidth => ServiceMarketplaceDesignSystem.Dialogs.DefaultWidth;
    protected string DialogCssClass => ServiceMarketplaceDesignSystem.Dialogs.ContentClass;

    private Task HandleConfirm(MouseEventArgs _) => OnConfirm.InvokeAsync();
    private Task HandleCancel(MouseEventArgs _) => OnCancel.InvokeAsync();

    internal Task TriggerConfirmAsync() => OnConfirm.InvokeAsync();
    internal Task TriggerCancelAsync() => OnCancel.InvokeAsync();
}
