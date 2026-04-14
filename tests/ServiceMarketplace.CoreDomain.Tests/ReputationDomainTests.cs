using ServiceMarketplace.Reputation.Domain;

namespace ServiceMarketplace.CoreDomain.Tests;

[TestClass]
public sealed class ReputationDomainTests
{
    [TestMethod]
    public void Review_Create_Requires_Valid_Rating_Comment_And_UtcTimestamp()
    {
        var invalidRating = Review.Create("review-1", "booking-1", "provider-1", "customer-1", 0, "Great work.", "idem-1", DateTime.UtcNow);
        var missingComment = Review.Create("review-1", "booking-1", "provider-1", "customer-1", 5, " ", "idem-1", DateTime.UtcNow);
        var nonUtc = Review.Create("review-1", "booking-1", "provider-1", "customer-1", 5, "Great work.", "idem-1", DateTime.Now);

        Assert.IsTrue(invalidRating.IsFailure);
        Assert.AreEqual("reputation.review.rating_invalid", invalidRating.Error!.Code);
        Assert.IsTrue(missingComment.IsFailure);
        Assert.AreEqual("reputation.review.comment_required", missingComment.Error!.Code);
        Assert.IsTrue(nonUtc.IsFailure);
        Assert.AreEqual("reputation.review.submitted_utc_required", nonUtc.Error!.Code);
    }

    [TestMethod]
    public void ProviderReputationSummary_Aggregates_Distribution_And_Average()
    {
        var updatedUtc = DateTime.SpecifyKind(new DateTime(2026, 4, 13, 12, 0, 0), DateTimeKind.Utc);
        var summary = ProviderReputationSummary.Empty("provider-1");

        Assert.IsTrue(summary.ApplyActiveReview(5, updatedUtc).IsSuccess);
        Assert.IsTrue(summary.ApplyActiveReview(4, updatedUtc.AddMinutes(1)).IsSuccess);
        Assert.IsTrue(summary.ApplyActiveReview(5, updatedUtc.AddMinutes(2)).IsSuccess);

        Assert.AreEqual(3, summary.TotalReviews);
        Assert.AreEqual(4.67m, summary.AverageRating);
        Assert.AreEqual(2, summary.RatingDistribution[5]);
        Assert.AreEqual(1, summary.RatingDistribution[4]);
        Assert.AreEqual(updatedUtc.AddMinutes(2), summary.LastUpdatedUtc);
    }
}
