using System.Globalization;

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

    public DateTime? ScheduledStartsOnUtc
    {
        get => BookingEditorDateTime.ParseDatePart(ScheduledStartsAtUtcText);
        set => ScheduledStartsAtUtcText = BookingEditorDateTime.WithDate(ScheduledStartsAtUtcText, value, new TimeOnly(9, 0));
    }

    public TimeOnly? ScheduledStartsTimeUtc
    {
        get => BookingEditorDateTime.ParseTimePart(ScheduledStartsAtUtcText);
        set => ScheduledStartsAtUtcText = BookingEditorDateTime.WithTime(ScheduledStartsAtUtcText, value, DateTime.UtcNow.Date);
    }

    public DateTime? ScheduledEndsOnUtc
    {
        get => BookingEditorDateTime.ParseDatePart(ScheduledEndsAtUtcText);
        set => ScheduledEndsAtUtcText = BookingEditorDateTime.WithDate(ScheduledEndsAtUtcText, value, new TimeOnly(11, 0));
    }

    public TimeOnly? ScheduledEndsTimeUtc
    {
        get => BookingEditorDateTime.ParseTimePart(ScheduledEndsAtUtcText);
        set => ScheduledEndsAtUtcText = BookingEditorDateTime.WithTime(ScheduledEndsAtUtcText, value, DateTime.UtcNow.Date.AddHours(2));
    }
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

    public DateTime? RequestedStartsOnUtc
    {
        get => BookingEditorDateTime.ParseDatePart(RequestedStartsAtUtcText);
        set => RequestedStartsAtUtcText = BookingEditorDateTime.WithDate(RequestedStartsAtUtcText, value, new TimeOnly(9, 0));
    }

    public TimeOnly? RequestedStartsTimeUtc
    {
        get => BookingEditorDateTime.ParseTimePart(RequestedStartsAtUtcText);
        set => RequestedStartsAtUtcText = BookingEditorDateTime.WithTime(RequestedStartsAtUtcText, value, DateTime.UtcNow.Date);
    }

    public DateTime? RequestedEndsOnUtc
    {
        get => BookingEditorDateTime.ParseDatePart(RequestedEndsAtUtcText);
        set => RequestedEndsAtUtcText = BookingEditorDateTime.WithDate(RequestedEndsAtUtcText, value, new TimeOnly(11, 0));
    }

    public TimeOnly? RequestedEndsTimeUtc
    {
        get => BookingEditorDateTime.ParseTimePart(RequestedEndsAtUtcText);
        set => RequestedEndsAtUtcText = BookingEditorDateTime.WithTime(RequestedEndsAtUtcText, value, DateTime.UtcNow.Date.AddHours(2));
    }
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

internal static class BookingEditorDateTime
{
    public static DateTime? ParseDatePart(string value)
        => DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var parsed)
            ? DateTime.SpecifyKind(parsed, DateTimeKind.Utc).Date
            : null;

    public static TimeOnly? ParseTimePart(string value)
        => DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var parsed)
            ? TimeOnly.FromDateTime(DateTime.SpecifyKind(parsed, DateTimeKind.Utc))
            : null;

    public static string WithDate(string currentValue, DateTime? date, TimeOnly fallbackTime)
    {
        if (!date.HasValue)
        {
            return string.Empty;
        }

        var time = ParseTimePart(currentValue) ?? fallbackTime;
        return new DateTime(
            date.Value.Year,
            date.Value.Month,
            date.Value.Day,
            time.Hour,
            time.Minute,
            0,
            DateTimeKind.Utc).ToString("O", CultureInfo.InvariantCulture);
    }

    public static string WithTime(string currentValue, TimeOnly? time, DateTime fallbackDate)
    {
        if (!time.HasValue)
        {
            return string.Empty;
        }

        var date = ParseDatePart(currentValue) ?? DateTime.SpecifyKind(fallbackDate.Date, DateTimeKind.Utc);
        return new DateTime(
            date.Year,
            date.Month,
            date.Day,
            time.Value.Hour,
            time.Value.Minute,
            0,
            DateTimeKind.Utc).ToString("O", CultureInfo.InvariantCulture);
    }
}
