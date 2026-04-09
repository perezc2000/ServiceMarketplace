namespace ServiceMarketplace.SharedKernel.Primitives;

public readonly record struct UtcDateTimeRange
{
    public UtcDateTimeRange(DateTime startsAtUtc, DateTime endsAtUtc)
    {
        if (startsAtUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Range start must be expressed in UTC.", nameof(startsAtUtc));
        }

        if (endsAtUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Range end must be expressed in UTC.", nameof(endsAtUtc));
        }

        if (endsAtUtc <= startsAtUtc)
        {
            throw new ArgumentOutOfRangeException(nameof(endsAtUtc), "Range end must be after the range start.");
        }

        StartsAtUtc = startsAtUtc;
        EndsAtUtc = endsAtUtc;
    }

    public DateTime StartsAtUtc { get; }

    public DateTime EndsAtUtc { get; }

    public bool Overlaps(UtcDateTimeRange other) => StartsAtUtc < other.EndsAtUtc && EndsAtUtc > other.StartsAtUtc;

    public bool Contains(DateTime instantUtc)
    {
        if (instantUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("The timestamp must be expressed in UTC.", nameof(instantUtc));
        }

        return instantUtc >= StartsAtUtc && instantUtc <= EndsAtUtc;
    }
}
