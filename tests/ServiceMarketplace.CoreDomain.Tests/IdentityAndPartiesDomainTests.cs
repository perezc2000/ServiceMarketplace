using ServiceMarketplace.Parties.Domain;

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
    public void ProviderProfile_Publish_Requires_Verification_Coverage_And_Payout_Readiness()
    {
        var createdUtc = DateTime.UtcNow;
        var provider = ProviderProfile.Create(
            "provider-1",
            "user-1",
            new ProviderBusinessIdentity("ACME Services", "US", "Individual"),
            "acme-services",
            "ACME Services",
            createdUtc).Value!;

        var publishWithoutPrerequisites = provider.Publish(createdUtc.AddMinutes(1));
        Assert.IsTrue(publishWithoutPrerequisites.IsFailure);
        Assert.AreEqual("parties.provider_profile.verification_required", publishWithoutPrerequisites.Error.Code);

        provider.AddCoverageZone(new CoverageZone("CAR-01", "Central", new GeoPoint(10.48m, -66.90m), 20), createdUtc.AddMinutes(2));
        provider.SetVerification(new ProviderVerification(ProviderVerificationStatus.Verified, createdUtc, createdUtc.AddMinutes(3), null, Array.Empty<string>()), createdUtc.AddMinutes(3));
        provider.SetPayoutReadiness(PayoutReadinessStatus.Ready, createdUtc.AddMinutes(4));

        var publishResult = provider.Publish(createdUtc.AddMinutes(5));

        Assert.IsTrue(publishResult.IsSuccess);
        Assert.IsTrue(provider.IsPubliclyVisible);
    }
}
