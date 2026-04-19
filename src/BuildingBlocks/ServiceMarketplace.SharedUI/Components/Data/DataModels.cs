namespace ServiceMarketplace.SharedUI.Components.Data;

public sealed record DataGridColumn<TItem>(string Header, Func<TItem, string?> Value, string? Width = null);
public sealed record ChartDatum(string Label, decimal Value);
