namespace ServiceMarketplace.SharedUI.Components.Feature.Marketplace;

public sealed class TaxonomyEditorModel
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string ParentCategoryId { get; set; } = string.Empty;
    public string Vertical { get; set; } = string.Empty;
    public string TagsCsv { get; set; } = string.Empty;
    public string SortOrderText { get; set; } = "0";
}
