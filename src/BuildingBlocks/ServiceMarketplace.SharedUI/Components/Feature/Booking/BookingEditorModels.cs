namespace ServiceMarketplace.SharedUI.Components.Feature.Booking;

public sealed class InstantBookingEditorModel
{
    public string OfferingId { get; set; } = string.Empty;
    public string CoverageZoneCode { get; set; } = string.Empty;
    public string ScheduledStartsAtUtcText { get; set; } = string.Empty;
    public string ScheduledEndsAtUtcText { get; set; } = string.Empty;
    public string Line1 { get; set; } = string.Empty;
    public string Line2 { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;
    public string CountryCode { get; set; } = "US";
    public string AddressType { get; set; } = "Service";
    public string CustomerNotes { get; set; } = string.Empty;
}

public sealed class BookingConfirmationEditorModel
{
    public string Line1 { get; set; } = string.Empty;
    public string Line2 { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;
    public string CountryCode { get; set; } = "US";
    public string AddressType { get; set; } = "Service";
    public string CustomerNotes { get; set; } = string.Empty;
}

public sealed class BookingRescheduleEditorModel
{
    public string RequestedStartsAtUtcText { get; set; } = string.Empty;
    public string RequestedEndsAtUtcText { get; set; } = string.Empty;
    public string Note { get; set; } = string.Empty;
}

public sealed class BookingReviewEditorModel
{
    public string RatingText { get; set; } = "5";
    public string Comment { get; set; } = string.Empty;
}

public sealed class ProviderBookingExecutionEditorModel
{
    public string DecisionNotes { get; set; } = string.Empty;
    public string RejectReason { get; set; } = string.Empty;
    public string EvidenceKeysCsv { get; set; } = string.Empty;
    public string CompletionSummary { get; set; } = string.Empty;
}
