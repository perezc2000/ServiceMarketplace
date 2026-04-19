using Microsoft.AspNetCore.Components;

namespace ServiceMarketplace.SharedUI.Components.Primitives;

public partial class StatusBadge : ComponentBase
{
    [Parameter, EditorRequired] public string Text { get; set; } = string.Empty;
    [Parameter] public StatusBadgeTone Tone { get; set; } = StatusBadgeTone.Neutral;

    protected string DisplayText => UiDisplayText.Humanize(Text);

    protected string ToneCssClass => Tone switch
    {
        StatusBadgeTone.Info => "info",
        StatusBadgeTone.Success => "success",
        StatusBadgeTone.Warning => "warning",
        StatusBadgeTone.Danger => "danger",
        _ => "neutral"
    };
}
