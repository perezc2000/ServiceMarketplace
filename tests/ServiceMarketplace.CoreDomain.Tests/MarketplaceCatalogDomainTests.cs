using ServiceMarketplace.Marketplace.Domain;

namespace ServiceMarketplace.CoreDomain.Tests;

[TestClass]
public sealed class MarketplaceCatalogDomainTests
{
    [TestMethod]
    public void ServiceCategory_Create_NormalizesSlugAndTags()
    {
        var result = ServiceCategory.Create(
            "category-1",
            "Residential Cleaning",
            " Residential-Cleaning ",
            null,
            "Home Services",
            ["Deep-Clean", "deep-clean", "Move-Out"],
            1,
            DateTime.UtcNow);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual("residential-cleaning", result.Value!.Slug);
        CollectionAssert.AreEqual(new[] { "deep-clean", "move-out" }, result.Value.Tags.ToArray());
    }

    [TestMethod]
    public void ServiceCategory_UpdateDetails_RejectsSelfParent()
    {
        var category = ServiceCategory.Create(
            "category-1",
            "Residential Cleaning",
            "residential-cleaning",
            null,
            null,
            [],
            0,
            DateTime.UtcNow).Value!;

        var result = category.UpdateDetails(
            "Residential Cleaning",
            "residential-cleaning",
            "category-1",
            null,
            [],
            0,
            DateTime.UtcNow);

        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual("marketplace.service_category.parent_invalid", result.Error.Code);
    }

    [TestMethod]
    public void ServiceOffering_Create_RejectsConflictingBookingModes()
    {
        var result = ServiceOffering.Create(
            "offering-1",
            "provider-1",
            "category-1",
            "Recurring cleaning",
            "Weekly recurring residential cleaning for apartments and family homes.",
            ServiceOfferingPricingModel.Fixed,
            75m,
            null,
            null,
            "USD",
            90,
            ZoneApplicabilityMode.ProviderCoverage,
            AvailabilityApplicabilityMode.ProviderAvailability,
            true,
            true,
            ["recurring", "cleaning"],
            DateTime.UtcNow);

        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual("marketplace.service_offering.mode_invalid", result.Error.Code);
    }

    [TestMethod]
    public void ServiceOffering_Create_RejectsInvalidRangePricing()
    {
        var result = ServiceOffering.Create(
            "offering-1",
            "provider-1",
            "category-1",
            "Move-out cleaning",
            "Detailed move-out cleaning with kitchen, bathroom, and appliance treatment.",
            ServiceOfferingPricingModel.Range,
            null,
            200m,
            120m,
            "USD",
            180,
            ZoneApplicabilityMode.ProviderCoverage,
            AvailabilityApplicabilityMode.ProviderAvailability,
            false,
            false,
            ["move-out", "deep-clean"],
            DateTime.UtcNow);

        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual("marketplace.service_offering.price_invalid", result.Error.Code);
    }

    [TestMethod]
    public void ServiceOffering_StateTransitions_AreExplicit_AndGuarded()
    {
        var createdUtc = DateTime.UtcNow;
        var offering = ServiceOffering.Create(
            "offering-1",
            "provider-1",
            "category-1",
            "Recurring cleaning",
            "Weekly recurring residential cleaning for apartments and family homes.",
            ServiceOfferingPricingModel.Fixed,
            75m,
            null,
            null,
            "USD",
            90,
            ZoneApplicabilityMode.ProviderCoverage,
            AvailabilityApplicabilityMode.ProviderAvailability,
            false,
            false,
            ["recurring", "cleaning"],
            createdUtc).Value!;

        Assert.IsTrue(offering.Activate(createdUtc.AddMinutes(5)).IsSuccess);

        var archiveWhileActive = offering.Archive(createdUtc.AddMinutes(10));
        Assert.IsTrue(archiveWhileActive.IsFailure);
        Assert.AreEqual("marketplace.service_offering.invalid_state", archiveWhileActive.Error.Code);

        Assert.IsTrue(offering.Deactivate(createdUtc.AddMinutes(15)).IsSuccess);
        Assert.IsTrue(offering.Archive(createdUtc.AddMinutes(20)).IsSuccess);

        var updateAfterArchive = offering.UpdateDetails(
            "category-1",
            "Archived offering",
            "Archived offerings can no longer be changed after this point in the lifecycle.",
            ServiceOfferingPricingModel.Fixed,
            95m,
            null,
            null,
            "USD",
            120,
            ZoneApplicabilityMode.ProviderCoverage,
            AvailabilityApplicabilityMode.ProviderAvailability,
            false,
            false,
            ["archived"],
            createdUtc.AddMinutes(25));

        Assert.IsTrue(updateAfterArchive.IsFailure);
        Assert.AreEqual("marketplace.service_offering.archived", updateAfterArchive.Error.Code);
    }
}
