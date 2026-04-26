namespace ServiceMarketplace.SharedUI.Components.Product;

public sealed record RecommendationItemModel(
    string Id,
    string Title,
    string Summary,
    string Meta,
    string? Badge = null);

public sealed record TimelineEntryModel(
    string Title,
    string Detail,
    string Status,
    string? TimestampLabel = null);

public sealed record AgendaItemModel(
    string Id,
    string Title,
    string TimeLabel,
    string Status,
    string? SecondaryText = null);

public sealed record ModerationSummaryMetricModel(
    string Label,
    string Value,
    string? SupportingText = null);
