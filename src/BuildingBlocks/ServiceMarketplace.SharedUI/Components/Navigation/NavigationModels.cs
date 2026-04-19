using Microsoft.AspNetCore.Components;

namespace ServiceMarketplace.SharedUI.Components.Navigation;

public sealed record TabItemModel(string Id, string Label, RenderFragment? Content = null, string? Badge = null);
public sealed record SegmentedOption(string Value, string Label, bool Disabled = false);
public sealed record AppNavItem(
    string Label,
    string Href,
    string? Icon = null,
    string? Badge = null,
    bool IsActive = false,
    IReadOnlyList<AppNavItem>? Children = null,
    bool IsExpanded = false,
    bool HasActiveChild = false);
