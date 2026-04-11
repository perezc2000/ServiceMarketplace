using ServiceMarketplace.Parties.Domain;
using ServiceMarketplace.SharedKernel.Primitives;

namespace ServiceMarketplace.CoreDomain.Tests;

[TestClass]
public sealed class IdentityAndPartiesDomainTests
{
    [TestMethod]
    public void User_Create_Normalizes_Email_And_Starts_Active()
    {
        var result = User.Create("user-1", "owner@example.com", "Owner", DateTime.UtcNow);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual("OWNER@EXAMPLE.COM", result.Value!.NormalizedEmail);
        Assert.AreEqual(UserStatus.Active, result.Value.Status);
    }

    [TestMethod]
    public void ProviderProfile_SubmitForReview_Requires_Core_Onboarding_Fields()
    {
        var createdUtc = DateTime.UtcNow;
        var provider = ProviderProfile.Create(
            "provider-1",
            "user-1",
            new ProviderBusinessIdentity("ACME Services", "US", "Individual"),
            "acme-services",
            "ACME Services",
            createdUtc).Value!;

        var submitWithoutPrerequisites = provider.SubmitForReview(createdUtc.AddMinutes(1));

        Assert.IsTrue(submitWithoutPrerequisites.IsFailure);
        Assert.AreEqual("parties.provider_profile.categories_required", submitWithoutPrerequisites.Error!.Code);
    }

    [TestMethod]
    public void ProviderProfile_Approve_ThenPublish_WhenVerification_And_Payout_Are_Ready()
    {
        var createdUtc = DateTime.UtcNow;
        var provider = ProviderProfile.Create(
            "provider-1",
            "user-1",
            new ProviderBusinessIdentity("ACME Services", "US", "Individual"),
            "acme-services",
            "ACME Services",
            createdUtc).Value!;

        var onboardingResult = provider.UpdateOnboarding(
            new ProviderBusinessIdentity("ACME Services", "US", "Individual"),
            "acme-services",
            "ACME Services",
            ["HOME_CLEANING"],
            new ProviderPricingBasis("FixedQuote", new Money(120m, "USD"), "per visit"),
            [new CoverageZone("CAR-01", "Central", new GeoPoint(10.48m, -66.90m), 20)],
            new AvailabilityProfile([new RecurringAvailabilityWindow(DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(17, 0))], Array.Empty<UtcDateTimeRange>(), createdUtc.AddMinutes(1)),
            [new PortfolioItem("portfolio-1", "Kitchen refresh", "Deep-cleaning and staging work.")],
            PayoutReadinessStatus.Ready,
            createdUtc.AddMinutes(1));
        var attachDocumentResult = provider.AttachDocument("document-1", createdUtc.AddMinutes(2));
        var submitResult = provider.SubmitForReview(createdUtc.AddMinutes(3));
        var startReviewResult = provider.StartReview("admin-1", "Starting review.", null, createdUtc.AddMinutes(4));
        var approveResult = provider.Approve("admin-1", "Everything checks out.", null, createdUtc.AddMinutes(5));
        var publishResult = provider.Publish(createdUtc.AddMinutes(6));

        Assert.IsTrue(onboardingResult.IsSuccess);
        Assert.IsTrue(attachDocumentResult.IsSuccess);
        Assert.IsTrue(submitResult.IsSuccess);
        Assert.IsTrue(startReviewResult.IsSuccess);
        Assert.IsTrue(approveResult.IsSuccess);
        Assert.IsTrue(publishResult.IsSuccess);
        Assert.AreEqual(ProviderVerificationStatus.Approved, provider.Verification.Status);
        Assert.AreEqual(ProviderOnboardingStatus.Approved, provider.OnboardingStatus);
        Assert.IsTrue(provider.IsPubliclyVisible);
    }
}
