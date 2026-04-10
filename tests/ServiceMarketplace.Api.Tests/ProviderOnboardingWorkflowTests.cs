using ServiceMarketplace.Contracts.Parties;
using ServiceMarketplace.Parties.Application.UseCases;
using ServiceMarketplace.Parties.Domain;
using ServiceMarketplace.Parties.Infrastructure.Persistence;
using ServiceMarketplace.SharedKernel.Results;
using ServiceMarketplace.SharedKernel.Security;

namespace ServiceMarketplace.Api.Tests;

[TestClass]
public sealed class ProviderOnboardingWorkflowTests
{
    [TestMethod]
    public async Task ProviderOnboarding_Workflow_Submits_Queues_And_Approves_Public_Profile()
    {
        var fixture = CreateFixture();
        var registration = await RegisterProviderAsync(fixture, "provider@example.com", "provider-slug", "provider-register");

        var document = await fixture.SubmitDocumentHandler.HandleAsync(
            new SubmitProviderDocumentCommand(
                registration.Value!.UserId,
                new UploadProviderDocumentRequest("Identity", "gov-id.pdf", "application/pdf", "providers/alicia/id.pdf", 2048, "document-idem-workflow")),
            CancellationToken.None);

        var submit = await fixture.SubmitForReviewHandler.HandleAsync(
            new SubmitProviderForReviewCommand(registration.Value.UserId, new SubmitProviderOnboardingRequest("submit-idem-workflow")),
            CancellationToken.None);

        var queue = await fixture.ListPendingHandler.HandleAsync(CancellationToken.None);
        var reviewSubmission = await fixture.GetReviewHandler.HandleAsync(new GetProviderReviewSubmissionQuery(registration.Value.ProviderProfileId!), CancellationToken.None);
        var approval = await fixture.ReviewHandler.HandleAsync(
            new ReviewProviderVerificationCommand(
                registration.Value.ProviderProfileId!,
                "admin-1",
                new ReviewProviderVerificationRequest("approve", "Provider approved for launch.", null, [document.Value!.Id], Array.Empty<string>(), "review-idem-workflow")),
            CancellationToken.None);

        var publicProfile = await fixture.PublicProfileHandler.HandleAsync(new GetProviderPublicProfileQuery("provider-slug"), CancellationToken.None);

        Assert.IsTrue(document.IsSuccess);
        Assert.IsTrue(submit.IsSuccess);
        Assert.IsTrue(queue.IsSuccess);
        Assert.HasCount(1, queue.Value!);
        Assert.IsTrue(reviewSubmission.IsSuccess);
        Assert.IsTrue(approval.IsSuccess);
        Assert.AreEqual(ProviderVerificationStatus.Approved.ToString(), approval.Value!.Onboarding.VerificationStatus);
        Assert.AreEqual(ProviderOnboardingStatus.Approved.ToString(), approval.Value.Onboarding.OnboardingStatus);
        Assert.IsTrue(approval.Value.Onboarding.IsProviderVisible);
        Assert.IsTrue(publicProfile.IsSuccess);
        CollectionAssert.Contains(publicProfile.Value!.TrustBadges.ToList(), "verified-provider");
    }

    [TestMethod]
    public async Task UploadProviderDocument_WithSameIdempotencyKey_ReplaysStableResult_And_DoesNotDuplicateMetadata()
    {
        var fixture = CreateFixture();
        var registration = await RegisterProviderAsync(fixture, "provider-doc@example.com", "provider-doc", "provider-register-doc");
        var request = new UploadProviderDocumentRequest("License", "license.pdf", "application/pdf", "providers/license.pdf", 4096, "document-idem-001");

        var first = await fixture.SubmitDocumentHandler.HandleAsync(new SubmitProviderDocumentCommand(registration.Value!.UserId, request), CancellationToken.None);
        var second = await fixture.SubmitDocumentHandler.HandleAsync(new SubmitProviderDocumentCommand(registration.Value.UserId, request), CancellationToken.None);
        var profile = await fixture.ProviderRepository.GetByUserIdAsync(registration.Value.UserId, CancellationToken.None);
        var documents = await fixture.DocumentRepository.ListByOwnerAsync(registration.Value.ProviderProfileId!, CancellationToken.None);

        Assert.IsTrue(first.IsSuccess);
        Assert.IsTrue(second.IsSuccess);
        Assert.AreEqual(first.Value!.Id, second.Value!.Id);
        Assert.AreEqual(1, documents.Count);
        Assert.AreEqual(1, profile!.Verification.DocumentIds.Count);
        Assert.AreEqual(first.Value.Id, profile.Verification.DocumentIds.Single());
    }

    [TestMethod]
    public async Task UploadProviderDocument_WithSameIdempotencyKeyAndDifferentPayload_ReturnsConflict()
    {
        var fixture = CreateFixture();
        var registration = await RegisterProviderAsync(fixture, "provider-doc-conflict@example.com", "provider-doc-conflict", "provider-register-doc-conflict");

        var first = await fixture.SubmitDocumentHandler.HandleAsync(
            new SubmitProviderDocumentCommand(
                registration.Value!.UserId,
                new UploadProviderDocumentRequest("License", "license-a.pdf", "application/pdf", "providers/license-a.pdf", 4096, "document-idem-002")),
            CancellationToken.None);

        var replay = await fixture.SubmitDocumentHandler.HandleAsync(
            new SubmitProviderDocumentCommand(
                registration.Value.UserId,
                new UploadProviderDocumentRequest("Certification", "license-b.pdf", "application/pdf", "providers/license-b.pdf", 4096, "document-idem-002")),
            CancellationToken.None);

        var documents = await fixture.DocumentRepository.ListByOwnerAsync(registration.Value.ProviderProfileId!, CancellationToken.None);

        Assert.IsTrue(first.IsSuccess);
        Assert.IsTrue(replay.IsFailure);
        Assert.AreEqual("parties.idempotency.conflict", replay.Error!.Code);
        Assert.AreEqual(1, documents.Count);
    }

    [TestMethod]
    public async Task SubmitProviderForReview_WithSameIdempotencyKey_ReplaysStableResult_And_DoesNotCorruptState()
    {
        var fixture = CreateFixture();
        var registration = await RegisterProviderAsync(fixture, "provider-submit@example.com", "provider-submit", "provider-register-submit");
        await fixture.SubmitDocumentHandler.HandleAsync(
            new SubmitProviderDocumentCommand(
                registration.Value!.UserId,
                new UploadProviderDocumentRequest("Identity", "identity.pdf", "application/pdf", "providers/identity.pdf", 1024, "document-idem-submit")),
            CancellationToken.None);

        var request = new SubmitProviderOnboardingRequest("submit-idem-001");
        var first = await fixture.SubmitForReviewHandler.HandleAsync(new SubmitProviderForReviewCommand(registration.Value.UserId, request), CancellationToken.None);
        var second = await fixture.SubmitForReviewHandler.HandleAsync(new SubmitProviderForReviewCommand(registration.Value.UserId, request), CancellationToken.None);
        var profile = await fixture.ProviderRepository.GetByUserIdAsync(registration.Value.UserId, CancellationToken.None);

        Assert.IsTrue(first.IsSuccess);
        Assert.IsTrue(second.IsSuccess);
        Assert.AreEqual(first.Value!.SubmittedUtc, second.Value!.SubmittedUtc);
        Assert.AreEqual(ProviderVerificationStatus.Pending, profile!.Verification.Status);
        Assert.AreEqual(ProviderOnboardingStatus.Submitted, profile.OnboardingStatus);
    }

    [TestMethod]
    public async Task SubmitProviderForReview_WithSameIdempotencyKeyAndDifferentPayload_ReturnsConflict()
    {
        var fixture = CreateFixture();
        var firstProvider = await RegisterProviderAsync(fixture, "provider-submit-a@example.com", "provider-submit-a", "provider-register-submit-a");
        var secondProvider = await RegisterProviderAsync(fixture, "provider-submit-b@example.com", "provider-submit-b", "provider-register-submit-b");

        await fixture.SubmitDocumentHandler.HandleAsync(new SubmitProviderDocumentCommand(firstProvider.Value!.UserId, new UploadProviderDocumentRequest("Identity", "a.pdf", "application/pdf", "providers/a.pdf", 512, "document-idem-submit-a")), CancellationToken.None);
        await fixture.SubmitDocumentHandler.HandleAsync(new SubmitProviderDocumentCommand(secondProvider.Value!.UserId, new UploadProviderDocumentRequest("Identity", "b.pdf", "application/pdf", "providers/b.pdf", 512, "document-idem-submit-b")), CancellationToken.None);

        var first = await fixture.SubmitForReviewHandler.HandleAsync(new SubmitProviderForReviewCommand(firstProvider.Value.UserId, new SubmitProviderOnboardingRequest("submit-idem-002")), CancellationToken.None);
        var replay = await fixture.SubmitForReviewHandler.HandleAsync(new SubmitProviderForReviewCommand(secondProvider.Value.UserId, new SubmitProviderOnboardingRequest("submit-idem-002")), CancellationToken.None);

        Assert.IsTrue(first.IsSuccess);
        Assert.IsTrue(replay.IsFailure);
        Assert.AreEqual("parties.idempotency.conflict", replay.Error!.Code);
    }

    [TestMethod]
    public async Task ReviewProviderVerification_WithSameIdempotencyKey_ReplaysStableResult_And_DoesNotApplyTwice()
    {
        var fixture = CreateFixture();
        var registration = await PrepareSubmittedProviderAsync(fixture, "provider-review@example.com", "provider-review", "provider-register-review");
        var document = (await fixture.DocumentRepository.ListByOwnerAsync(registration.ProviderProfileId, CancellationToken.None)).Single();
        var request = new ReviewProviderVerificationRequest("approve", "Approved once.", null, [document.Id], Array.Empty<string>(), "review-idem-001");

        var first = await fixture.ReviewHandler.HandleAsync(new ReviewProviderVerificationCommand(registration.ProviderProfileId, "admin-1", request), CancellationToken.None);
        var second = await fixture.ReviewHandler.HandleAsync(new ReviewProviderVerificationCommand(registration.ProviderProfileId, "admin-1", request), CancellationToken.None);
        var profile = await fixture.ProviderRepository.GetByIdAsync(registration.ProviderProfileId, CancellationToken.None);
        var persistedDocuments = await fixture.DocumentRepository.ListByOwnerAsync(registration.ProviderProfileId, CancellationToken.None);

        Assert.IsTrue(first.IsSuccess);
        Assert.IsTrue(second.IsSuccess);
        Assert.AreEqual(first.Value!.Onboarding.ReviewedUtc, second.Value!.Onboarding.ReviewedUtc);
        Assert.AreEqual(ProviderVerificationStatus.Approved, profile!.Verification.Status);
        Assert.IsTrue(persistedDocuments.All(item => item.VerificationStatus == DocumentVerificationStatus.Approved));
    }

    [TestMethod]
    public async Task ReviewProviderVerification_WithSameIdempotencyKeyAndDifferentPayload_ReturnsConflict()
    {
        var fixture = CreateFixture();
        var registration = await PrepareSubmittedProviderAsync(fixture, "provider-review-conflict@example.com", "provider-review-conflict", "provider-register-review-conflict");
        var document = (await fixture.DocumentRepository.ListByOwnerAsync(registration.ProviderProfileId, CancellationToken.None)).Single();

        var first = await fixture.ReviewHandler.HandleAsync(
            new ReviewProviderVerificationCommand(
                registration.ProviderProfileId,
                "admin-1",
                new ReviewProviderVerificationRequest("approve", "Approved.", null, [document.Id], Array.Empty<string>(), "review-idem-002")),
            CancellationToken.None);

        var replay = await fixture.ReviewHandler.HandleAsync(
            new ReviewProviderVerificationCommand(
                registration.ProviderProfileId,
                "admin-1",
                new ReviewProviderVerificationRequest("reject", "Rejected instead.", "Conflicting moderation.", Array.Empty<string>(), [document.Id], "review-idem-002")),
            CancellationToken.None);

        Assert.IsTrue(first.IsSuccess);
        Assert.IsTrue(replay.IsFailure);
        Assert.AreEqual("parties.idempotency.conflict", replay.Error!.Code);
    }

    private static async Task<ProviderRegistrationResult> PrepareSubmittedProviderAsync(ProviderWorkflowFixture fixture, string email, string slug, string idempotencyKey)
    {
        var registration = await RegisterProviderAsync(fixture, email, slug, idempotencyKey);
        await fixture.SubmitDocumentHandler.HandleAsync(
            new SubmitProviderDocumentCommand(
                registration.Value!.UserId,
                new UploadProviderDocumentRequest("License", "license.pdf", "application/pdf", $"providers/{slug}/license.pdf", 1024, $"document-{slug}")),
            CancellationToken.None);
        await fixture.SubmitForReviewHandler.HandleAsync(
            new SubmitProviderForReviewCommand(registration.Value.UserId, new SubmitProviderOnboardingRequest($"submit-{slug}")),
            CancellationToken.None);

        return new ProviderRegistrationResult(registration.Value.UserId, registration.Value.ProviderProfileId!);
    }

    private static async Task<Result<PartyProfileSnapshot>> RegisterProviderAsync(ProviderWorkflowFixture fixture, string email, string slug, string idempotencyKey)
        => await fixture.RegisterProviderHandler.HandleAsync(
            new RegisterProviderPartyCommand(
                email,
                "Alicia Provider",
                slug,
                "Alicia Home Services",
                "Alicia Home Services LLC",
                "US",
                "Company",
                new UpdateProviderProfileRequest(
                    "Alicia Provider",
                    slug,
                    "Alicia Home Services",
                    "Alicia Home Services LLC",
                    "US",
                    "Company",
                    ["HOME_CLEANING"],
                    new ProviderPricingBasisInput("FixedQuote", 120m, "USD", "per visit"),
                    PayoutReadinessStatus.Ready.ToString(),
                    [new CoverageZoneInput("CAR-01", "Central", 10.48m, -66.90m, 20)],
                    [new PortfolioItemInput("portfolio-1", "Move-out clean", "Residential deep-cleaning package")],
                    [new AvailabilityWindowInput(DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(17, 0))],
                    [])),
            CancellationToken.None);

    private static ProviderWorkflowFixture CreateFixture()
    {
        var userRepository = new InMemoryUserRepository();
        var providerRepository = new InMemoryProviderProfileRepository();
        var documentRepository = new InMemoryUploadedDocumentRepository();
        var idempotencyRepository = new InMemoryPartyCommandIdempotencyRepository();
        var idempotentExecutor = new PartiesIdempotentCommandExecutor(idempotencyRepository, TimeProvider.System);

        return new ProviderWorkflowFixture(
            userRepository,
            providerRepository,
            documentRepository,
            new RegisterProviderPartyHandler(userRepository, providerRepository, TimeProvider.System),
            new UpdateProviderProfileHandler(userRepository, providerRepository, TimeProvider.System),
            new SubmitProviderDocumentHandler(providerRepository, documentRepository, idempotentExecutor, TimeProvider.System),
            new SubmitProviderForReviewHandler(providerRepository, userRepository, documentRepository, idempotentExecutor, TimeProvider.System),
            new ListPendingProviderReviewsHandler(providerRepository, userRepository, documentRepository),
            new GetProviderReviewSubmissionHandler(providerRepository, userRepository, documentRepository),
            new ReviewProviderVerificationHandler(providerRepository, documentRepository, userRepository, idempotentExecutor, TimeProvider.System),
            new GetProviderPublicProfileHandler(providerRepository, userRepository, documentRepository));
    }

    private sealed record ProviderRegistrationResult(string UserId, string ProviderProfileId);

    private sealed record ProviderWorkflowFixture(
        InMemoryUserRepository UserRepository,
        InMemoryProviderProfileRepository ProviderRepository,
        InMemoryUploadedDocumentRepository DocumentRepository,
        RegisterProviderPartyHandler RegisterProviderHandler,
        UpdateProviderProfileHandler UpdateProviderHandler,
        SubmitProviderDocumentHandler SubmitDocumentHandler,
        SubmitProviderForReviewHandler SubmitForReviewHandler,
        ListPendingProviderReviewsHandler ListPendingHandler,
        GetProviderReviewSubmissionHandler GetReviewHandler,
        ReviewProviderVerificationHandler ReviewHandler,
        GetProviderPublicProfileHandler PublicProfileHandler);
}
