namespace ServiceMarketplace.SharedUI.Components.Inputs;

public sealed record SelectInputOption(string Value, string Label, string? Description = null, bool Disabled = false);
public sealed record RadioGroupOption(string Value, string Label, string? Description = null, bool Disabled = false);
public sealed record DateRangeValue(DateTime? Start, DateTime? End);
