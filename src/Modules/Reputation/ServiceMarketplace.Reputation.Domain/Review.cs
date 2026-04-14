using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.Reputation.Domain;

public sealed class Review
{
    private Review(
        string id,
        string bookingId,
        string providerId,
        string customerId,
        int rating,
        string comment,
        ReviewStatus status,
        string? idempotencyKey,
        DateTime submittedAtUtc,
        DateTime? moderatedAtUtc)
    {
        Id = id;
        BookingId = bookingId;
        ProviderId = providerId;
        CustomerId = customerId;
        Rating = rating;
        Comment = comment;
        Status = status;
        IdempotencyKey = idempotencyKey;
        SubmittedAtUtc = submittedAtUtc;
        ModeratedAtUtc = moderatedAtUtc;
    }

    public string Id { get; }
    public string BookingId { get; }
    public string ProviderId { get; }
    public string CustomerId { get; }
    public int Rating { get; }
    public string Comment { get; }
    public ReviewStatus Status { get; private set; }
    public string? IdempotencyKey { get; }
    public DateTime SubmittedAtUtc { get; }
    public DateTime? ModeratedAtUtc { get; private set; }

    public static Result<Review> Create(
        string id,
        string bookingId,
        string providerId,
        string customerId,
        int rating,
        string comment,
        string? idempotencyKey,
        DateTime submittedAtUtc)
    {
        if (new[] { id, bookingId, providerId, customerId }.Any(string.IsNullOrWhiteSpace))
        {
            return Result<Review>.Failure(new Error("reputation.review.required", "Review metadata is incomplete."));
        }

        if (rating is < 1 or > 5)
        {
            return Result<Review>.Failure(new Error("reputation.review.rating_invalid", "Review ratings must be between 1 and 5."));
        }

        var normalizedComment = NormalizeComment(comment);
        if (string.IsNullOrWhiteSpace(normalizedComment))
        {
            return Result<Review>.Failure(new Error("reputation.review.comment_required", "A review comment is required."));
        }

        if (submittedAtUtc.Kind != DateTimeKind.Utc)
        {
            return Result<Review>.Failure(new Error("reputation.review.submitted_utc_required", "Review timestamps must use UTC."));
        }

        return Result<Review>.Success(new Review(
            id.Trim(),
            bookingId.Trim(),
            providerId.Trim(),
            customerId.Trim(),
            rating,
            normalizedComment,
            ReviewStatus.Active,
            string.IsNullOrWhiteSpace(idempotencyKey) ? null : idempotencyKey.Trim(),
            submittedAtUtc,
            null));
    }

    public Result Flag(DateTime moderatedAtUtc)
        => SetStatus(ReviewStatus.Flagged, moderatedAtUtc, "reputation.review.flagged_utc_required");

    public Result Hide(DateTime moderatedAtUtc)
        => SetStatus(ReviewStatus.Hidden, moderatedAtUtc, "reputation.review.hidden_utc_required");

    public Result Remove(DateTime moderatedAtUtc)
        => SetStatus(ReviewStatus.Removed, moderatedAtUtc, "reputation.review.removed_utc_required");

    private Result SetStatus(ReviewStatus status, DateTime moderatedAtUtc, string code)
    {
        if (moderatedAtUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error(code, "Review moderation must use UTC."));
        }

        Status = status;
        ModeratedAtUtc = moderatedAtUtc;
        return Result.Success();
    }

    private static string NormalizeComment(string? value) => string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
}
