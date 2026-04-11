using ServiceMarketplace.Parties.Domain;
using ServiceMarketplace.SharedKernel.Primitives;

namespace ServiceMarketplace.CoreDomain.Tests;

[TestClass]
public sealed class ProviderVerificationDomainTests
{
    [TestMethod]
    public void ProviderVerification_Reject_Requires_A_Review_Note()
    {
        var verification = ProviderVerification.Pending(DateTime.UtcNow);
        var attachResult = verification.AttachDocument("doc-1", DateTime.UtcNow.AddSeconds(30));
        var submitResult = verification.SubmitForReview(DateTime.UtcNow.AddMinutes(1));
        var rejectResult = verification.Reject("admin-1", string.Empty, null, DateTime.UtcNow.AddMinutes(2));

        Assert.IsTrue(attachResult.IsSuccess);
        Assert.IsTrue(submitResult.IsSuccess);
        Assert.IsTrue(rejectResult.IsFailure);
        Assert.AreEqual("parties.provider_verification.review_notes_required", rejectResult.Error!.Code);
    }

    [TestMethod]
    public void ProviderProfile_Updating_After_Approval_Reopens_Review_And_Hides_Profile()
    {
        var createdUtc = DateTime.UtcNow;
        var profile = ProviderProfile.Create(
            "provider-1",
            "user-1",
            new ProviderBusinessIdentity("ACME Services", "US", "Individual"),
            "acme-services",
            "ACME Services",
            createdUtc).Value!;

        _ = profile.UpdateOnboarding(
            new ProviderBusinessIdentity("ACME Services", "US", "Individual"),
            "acme-services",
            "ACME Services",
            ["PLUMBING"],
            new ProviderPricingBasis("FixedQuote", new Money(150m, "USD"), "per visit"),
            [new CoverageZone("CAR-01", "Central", new GeoPoint(10.4m, -66.9m), 20)],
            new AvailabilityProfile([new RecurringAvailabilityWindow(DayOfWeek.Tuesday, new TimeOnly(9, 0), new TimeOnly(17, 0))], Array.Empty<UtcDateTimeRange>(), createdUtc.AddMinutes(1)),
            [new PortfolioItem("portfolio-1", "Pipe repair", "Residential repair work")],
            PayoutReadinessStatus.Ready,
            createdUtc.AddMinutes(1));
        _ = profile.AttachDocument("doc-1", createdUtc.AddMinutes(2));
        _ = profile.SubmitForReview(createdUtc.AddMinutes(3));
        _ = profile.StartReview("admin-1", "Review started.", null, createdUtc.AddMinutes(4));
        _ = profile.Approve("admin-1", "Approved.", null, createdUtc.AddMinutes(5));

        var updateResult = profile.UpdateOnboarding(
            new ProviderBusinessIdentity("ACME Services LLC", "US", "Company"),
            "acme-services",
            "ACME Services Pro",
            ["PLUMBING", "DRAIN_CLEANING"],
            new ProviderPricingBasis("StartingAt", new Money(175m, "USD"), "per call"),
            [new CoverageZone("CAR-01", "Central", new GeoPoint(10.4m, -66.9m), 25)],
            new AvailabilityProfile([new RecurringAvailabilityWindow(DayOfWeek.Wednesday, new TimeOnly(10, 0), new TimeOnly(16, 0))], Array.Empty<UtcDateTimeRange>(), createdUtc.AddMinutes(6)),
            [new PortfolioItem("portfolio-2", "Drain clean", "High pressure cleaning")],
            PayoutReadinessStatus.Ready,
            createdUtc.AddMinutes(6));

        Assert.IsTrue(updateResult.IsSuccess);
        Assert.AreEqual(ProviderOnboardingStatus.ActionRequired, profile.OnboardingStatus);
        Assert.AreEqual(ProviderVerificationStatus.Pending, profile.Verification.Status);
        Assert.IsFalse(profile.IsPubliclyVisible);
    }
}
