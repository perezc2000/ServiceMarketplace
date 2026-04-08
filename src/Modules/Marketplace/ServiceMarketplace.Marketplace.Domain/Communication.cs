using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.Marketplace.Domain;

public sealed class Review
{
    private Review(string id, string bookingId, string customerId, string providerId, int rating, string comment, ReviewStatus status, DateTime createdUtc, DateTime? publishedUtc)
    {
        Id = id;
        BookingId = bookingId;
        CustomerId = customerId;
        ProviderId = providerId;
        Rating = rating;
        Comment = comment;
        Status = status;
        CreatedUtc = createdUtc;
        PublishedUtc = publishedUtc;
    }

    public string Id { get; }
    public string BookingId { get; }
    public string CustomerId { get; }
    public string ProviderId { get; }
    public int Rating { get; }
    public string Comment { get; }
    public ReviewStatus Status { get; private set; }
    public DateTime CreatedUtc { get; }
    public DateTime? PublishedUtc { get; private set; }

    public static Result<Review> Create(string id, string bookingId, string customerId, string providerId, int rating, string comment, DateTime createdUtc)
    {
        if (new[] { id, bookingId, customerId, providerId, comment }.Any(string.IsNullOrWhiteSpace))
        {
            return Result<Review>.Failure(new Error("marketplace.review.required", "Review metadata is incomplete."));
        }

        if (rating is < 1 or > 5)
        {
            return Result<Review>.Failure(new Error("marketplace.review.rating_invalid", "Review ratings must be between 1 and 5."));
        }

        if (createdUtc.Kind != DateTimeKind.Utc)
        {
            return Result<Review>.Failure(new Error("marketplace.review.created_utc_required", "Review timestamps must use UTC."));
        }

        return Result<Review>.Success(new Review(id.Trim(), bookingId.Trim(), customerId.Trim(), providerId.Trim(), rating, comment.Trim(), ReviewStatus.PendingModeration, createdUtc, null));
    }

    public Result Publish(DateTime publishedUtc)
    {
        if (publishedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("marketplace.review.published_utc_required", "Review publication must use UTC."));
        }

        Status = ReviewStatus.Published;
        PublishedUtc = publishedUtc;
        return Result.Success();
    }

    public Result Hide(DateTime reviewedUtc)
    {
        if (reviewedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("marketplace.review.hidden_utc_required", "Review moderation must use UTC."));
        }

        Status = ReviewStatus.Hidden;
        return Result.Success();
    }
}

public sealed class RatingSummary
{
    private RatingSummary(string providerId, decimal averageRating, int totalReviews, IReadOnlyDictionary<int, int> ratingCounts, DateTime updatedUtc)
    {
        ProviderId = providerId;
        AverageRating = averageRating;
        TotalReviews = totalReviews;
        RatingCounts = ratingCounts;
        UpdatedUtc = updatedUtc;
    }

    public string ProviderId { get; }
    public decimal AverageRating { get; private set; }
    public int TotalReviews { get; private set; }
    public IReadOnlyDictionary<int, int> RatingCounts { get; private set; }
    public DateTime UpdatedUtc { get; private set; }

    public static RatingSummary Empty(string providerId, DateTime updatedUtc)
    {
        if (string.IsNullOrWhiteSpace(providerId))
        {
            throw new ArgumentException("Provider id is required.", nameof(providerId));
        }

        if (updatedUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Rating summary timestamps must use UTC.", nameof(updatedUtc));
        }

        return new RatingSummary(providerId.Trim(), 0m, 0, new Dictionary<int, int> { [1] = 0, [2] = 0, [3] = 0, [4] = 0, [5] = 0 }, updatedUtc);
    }

    public Result ApplyPublishedReview(int rating, DateTime updatedUtc)
    {
        if (rating is < 1 or > 5)
        {
            return Result.Failure(new Error("marketplace.rating_summary.rating_invalid", "Rating values must be between 1 and 5."));
        }

        if (updatedUtc.Kind != DateTimeKind.Utc)
        {
            return Result.Failure(new Error("marketplace.rating_summary.updated_utc_required", "Rating summary updates must use UTC."));
        }

        var counts = new Dictionary<int, int>(RatingCounts)
        {
            [rating] = RatingCounts.GetValueOrDefault(rating) + 1
        };

        TotalReviews += 1;
        RatingCounts = counts;
        AverageRating = decimal.Round(counts.Sum(pair => pair.Key * pair.Value) / (decimal)TotalReviews, 2, MidpointRounding.AwayFromZero);
        UpdatedUtc = updatedUtc;
        return Result.Success();
    }
}

public enum ReviewStatus
{
    PendingModeration = 1,
    Published = 2,
    Hidden = 3
}
