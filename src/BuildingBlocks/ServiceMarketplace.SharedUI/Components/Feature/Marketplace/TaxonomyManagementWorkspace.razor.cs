using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ServiceMarketplace.Contracts.Marketplace;
using ServiceMarketplace.SharedUI.Components.Feedback;
using ServiceMarketplace.SharedUI.Components.Primitives;

namespace ServiceMarketplace.SharedUI.Components.Feature.Marketplace;

public partial class TaxonomyManagementWorkspace : ComponentBase
{
    [Parameter] public bool IsLoaded { get; set; }
    [Parameter] public bool IsBusy { get; set; }
    [Parameter] public string? ErrorMessage { get; set; }
    [Parameter] public string? StatusMessage { get; set; }
    [Parameter] public string LoadingText { get; set; } = "Loading taxonomy catalog...";
    [Parameter] public string Title { get; set; } = "Service taxonomy";
    [Parameter] public string Description { get; set; } = "Manage discovery taxonomy, hierarchy, vertical metadata, and active state.";
    [Parameter, EditorRequired] public TaxonomyEditorModel Editor { get; set; } = new();
    [Parameter] public IReadOnlyList<ServiceCategoryResponse> Categories { get; set; } = Array.Empty<ServiceCategoryResponse>();
    [Parameter] public EventCallback<string> OnSelectCategory { get; set; }
    [Parameter] public EventCallback OnSave { get; set; }
    [Parameter] public EventCallback OnReset { get; set; }
    [Parameter] public EventCallback<CategoryActivationRequest> OnActivationChange { get; set; }

    internal string EditorTitle => string.IsNullOrWhiteSpace(Editor.Id) ? "Create category" : "Edit category";

    internal string ResolveParentLabel(ServiceCategoryResponse category)
        => Categories.FirstOrDefault(parent => string.Equals(parent.Id, category.ParentCategoryId, StringComparison.OrdinalIgnoreCase))?.Name
           ?? "Top-level";

    internal void SetName(string value) => Editor.Name = value;
    internal void SetSlug(string value) => Editor.Slug = value;
    internal void SetVertical(string value) => Editor.Vertical = value;
    internal void SetTagsCsv(string value) => Editor.TagsCsv = value;
    internal void SetSortOrder(string value) => Editor.SortOrderText = value;
    internal void SetParentCategory(string value) => Editor.ParentCategoryId = value;

    private void HandleParentChanged(ChangeEventArgs args) => SetParentCategory(args.Value?.ToString() ?? string.Empty);
    private Task HandleSave(MouseEventArgs _) => OnSave.InvokeAsync();
    private Task HandleReset(MouseEventArgs _) => OnReset.InvokeAsync();
    private Task HandleActivation(bool isActive, MouseEventArgs _)
        => OnActivationChange.InvokeAsync(new CategoryActivationRequest(Editor.Id, isActive));

    internal Task TriggerSelectCategoryAsync(string categoryId) => OnSelectCategory.InvokeAsync(categoryId);
    internal Task TriggerSaveAsync() => OnSave.InvokeAsync();
    internal Task TriggerResetAsync() => OnReset.InvokeAsync();
    internal Task TriggerActivationChangeAsync(string categoryId, bool isActive)
        => OnActivationChange.InvokeAsync(new CategoryActivationRequest(categoryId, isActive));
}
