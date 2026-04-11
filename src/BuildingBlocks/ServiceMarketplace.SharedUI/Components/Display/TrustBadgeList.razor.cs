using Microsoft.AspNetCore.Components;

namespace ServiceMarketplace.SharedUI.Components.Display;

public partial class TrustBadgeList : ComponentBase
{
    [Parameter] public IReadOnlyList<string> Badges { get; set; } = Array.Empty<string>();
    [Parameter] public string EmptyLabel { get; set; } = "Trust signals pending";
}
