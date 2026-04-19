namespace ServiceMarketplace.SharedUI.Components.Hybrid;

public sealed record ReviewModerationRowModel(
    string Id,
    string ProviderName,
    string CustomerName,
    string RatingLabel,
    string Status,
    string SubmittedLabel);

public sealed record IncidentWorkspaceItemModel(
    string Id,
    string Title,
    string Severity,
    string Status,
    string Owner,
    string UpdatedLabel);
