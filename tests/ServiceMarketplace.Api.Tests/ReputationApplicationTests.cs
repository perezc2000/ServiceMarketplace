using ServiceMarketplace.Reputation.Application.Abstractions;
using ServiceMarketplace.Reputation.Application.UseCases;
using ServiceMarketplace.Reputation.Domain;

namespace ServiceMarketplace.Api.Tests;

[TestClass]
public sealed class ReputationApplicationTests
{
    [TestMethod]
    public async Task SubmitCustomerBookingReviewHandler_Creates_Review_And_Updates_Summary()
    {
        var utcNow = Utc(2026, 4, 13, 10, 0, 0);
        var reviewRepository = new InMemoryReviewRepository();
        var summaryRepository = new InMemorySummaryRepository();
        var bookingGateway = new StubBookingReviewEligibilityGateway(
            new BookingReviewEligibility("booking-1", "provider-1", "customer-1", true));

        var handler = new SubmitCustomerBookingReviewHandler(
            bookingGateway,
            reviewRepository,
            summaryRepository,
            new FrozenTimeProvider(utcNow));

        var result = await handler.HandleAsync(
            new SubmitCustomerBookingReviewCommand(
                "booking-1",
                "Bearer access-token",
                new ServiceMarketplace.Contracts.Reputation.CreateReviewRequest(5, "Excellent job.", "review-idem-1")),
            CancellationToken.None);

        Assert.IsTrue(result.IsSuccess);
        Assert.IsFalse(result.Value!.CanSubmitReview);
        Assert.AreEqual("provider-1", result.Value.ProviderId);
        Assert.IsNotNull(result.Value.Review);
        Assert.AreEqual(1, reviewRepository.Count);
        Assert.AreEqual(1, summaryRepository.Count);
        Assert.AreEqual(5m, summaryRepository.Items["provider-1"].AverageRating);
    }

    [TestMethod]
    public async Task SubmitCustomerBookingReviewHandler_Replays_Duplicate_Submission_ByBooking()
    {
        var utcNow = Utc(2026, 4, 13, 10, 0, 0);
        var reviewRepository = new InMemoryReviewRepository();
        var summaryRepository = new InMemorySummaryRepository();
        var bookingGateway = new StubBookingReviewEligibilityGateway(
            new BookingReviewEligibility("booking-1", "provider-1", "customer-1", true));

        var handler = new SubmitCustomerBookingReviewHandler(
            bookingGateway,
            reviewRepository,
            summaryRepository,
            new FrozenTimeProvider(utcNow));

        var first = await handler.HandleAsync(
            new SubmitCustomerBookingReviewCommand(
                "booking-1",
                "Bearer access-token",
                new ServiceMarketplace.Contracts.Reputation.CreateReviewRequest(5, "Excellent job.", "review-idem-1")),
            CancellationToken.None);

        var replay = await handler.HandleAsync(
            new SubmitCustomerBookingReviewCommand(
                "booking-1",
                "Bearer access-token",
                new ServiceMarketplace.Contracts.Reputation.CreateReviewRequest(5, "Excellent job.", "review-idem-1")),
            CancellationToken.None);

        Assert.IsTrue(first.IsSuccess);
        Assert.IsTrue(replay.IsSuccess);
        Assert.AreEqual(first.Value!.Review!.Id, replay.Value!.Review!.Id);
        Assert.AreEqual(1, reviewRepository.Count);
        Assert.AreEqual(1, summaryRepository.Count);
    }

    [TestMethod]
    public async Task SubmitCustomerBookingReviewHandler_Rejects_Ineligible_Booking()
    {
        var handler = new SubmitCustomerBookingReviewHandler(
            new StubBookingReviewEligibilityGateway(new BookingReviewEligibility("booking-1", "provider-1", "customer-1", false)),
            new InMemoryReviewRepository(),
            new InMemorySummaryRepository(),
            new FrozenTimeProvider(Utc(2026, 4, 13, 10, 0, 0)));

        var result = await handler.HandleAsync(
            new SubmitCustomerBookingReviewCommand(
                "booking-1",
                "Bearer access-token",
                new ServiceMarketplace.Contracts.Reputation.CreateReviewRequest(5, "Excellent job.", "review-idem-1")),
            CancellationToken.None);

        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual("reputation.review.ineligible", result.Error!.Code);
    }

    [TestMethod]
    public async Task GetCustomerBookingReviewContextHandler_Returns_Existing_Review_And_Disables_Submission()
    {
        var utcNow = Utc(2026, 4, 13, 10, 0, 0);
        var reviewRepository = new InMemoryReviewRepository();
        var review = Review.Create("review-1", "booking-1", "provider-1", "customer-1", 4, "Solid work.", "idem-1", utcNow).Value!;
        await reviewRepository.SaveAsync(review, CancellationToken.None);

        var handler = new GetCustomerBookingReviewContextHandler(
            new StubBookingReviewEligibilityGateway(new BookingReviewEligibility("booking-1", "provider-1", "customer-1", true)),
            reviewRepository);

        var result = await handler.HandleAsync(new GetCustomerBookingReviewContextQuery("booking-1", "Bearer access-token"), CancellationToken.None);

        Assert.IsTrue(result.IsSuccess);
        Assert.IsFalse(result.Value!.CanSubmitReview);
        Assert.IsNotNull(result.Value.Review);
        Assert.AreEqual("review-1", result.Value.Review!.Id);
    }

    [TestMethod]
    public async Task FilterProvidersByMinimumRatingHandler_Returns_ReputationOwned_FilteredSet()
    {
        var summaryRepository = new InMemorySummaryRepository();
        await summaryRepository.SaveAsync(
            ProviderReputationSummary.Rehydrate("provider-1", new Dictionary<int, int> { [1] = 0, [2] = 0, [3] = 0, [4] = 0, [5] = 2 }, Utc(2026, 4, 13, 10, 0, 0)),
            CancellationToken.None);
        await summaryRepository.SaveAsync(
            ProviderReputationSummary.Rehydrate("provider-2", new Dictionary<int, int> { [1] = 0, [2] = 1, [3] = 0, [4] = 0, [5] = 0 }, Utc(2026, 4, 13, 10, 5, 0)),
            CancellationToken.None);

        var handler = new FilterProvidersByMinimumRatingHandler(summaryRepository);
        var result = await handler.HandleAsync(new FilterProvidersByMinimumRatingCommand(["provider-1", "provider-2", "provider-3"], 4.5m), CancellationToken.None);

        Assert.IsTrue(result.IsSuccess);
        CollectionAssert.AreEqual(new[] { "provider-1" }, result.Value!.ProviderIds);
        Assert.AreEqual(1, result.Value.TotalProviders);
    }

    private static DateTime Utc(int year, int month, int day, int hour, int minute, int second)
        => DateTime.SpecifyKind(new DateTime(year, month, day, hour, minute, second), DateTimeKind.Utc);

    private sealed class FrozenTimeProvider(DateTime utcNow) : TimeProvider
    {
        private readonly DateTimeOffset now = new(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc));
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class StubBookingReviewEligibilityGateway(BookingReviewEligibility eligibility) : IBookingReviewEligibilityGateway
    {
        public Task<ServiceMarketplace.SharedKernel.Results.Result<BookingReviewEligibility>> ValidateCustomerReviewEligibilityAsync(string bookingId, string accessToken, CancellationToken cancellationToken)
            => Task.FromResult(ServiceMarketplace.SharedKernel.Results.Result<BookingReviewEligibility>.Success(eligibility));
    }

    private sealed class InMemoryReviewRepository : IReviewRepository
    {
        public Dictionary<string, Review> Items { get; } = new(StringComparer.OrdinalIgnoreCase);
        public int Count => Items.Count;

        public Task<Review?> GetByBookingIdAsync(string bookingId, CancellationToken cancellationToken)
            => Task.FromResult(Items.Values.FirstOrDefault(item => string.Equals(item.BookingId, bookingId, StringComparison.OrdinalIgnoreCase)));

        public Task<Review?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken)
            => Task.FromResult(Items.Values.FirstOrDefault(item => string.Equals(item.IdempotencyKey, idempotencyKey, StringComparison.OrdinalIgnoreCase)));

        public Task<IReadOnlyList<Review>> ListActiveForProviderAsync(string providerId, int take, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<Review>>(Items.Values
                .Where(item => string.Equals(item.ProviderId, providerId, StringComparison.OrdinalIgnoreCase) && item.Status == ReviewStatus.Active)
                .Take(take)
                .ToArray());

        public Task SaveAsync(Review review, CancellationToken cancellationToken)
        {
            Items[review.Id] = review;
            return Task.CompletedTask;
        }
    }

    private sealed class InMemorySummaryRepository : IProviderReputationSummaryRepository
    {
        public Dictionary<string, ProviderReputationSummary> Items { get; } = new(StringComparer.OrdinalIgnoreCase);
        public int Count => Items.Count;

        public Task<ProviderReputationSummary?> GetByProviderIdAsync(string providerId, CancellationToken cancellationToken)
            => Task.FromResult(Items.GetValueOrDefault(providerId));

        public Task<IReadOnlyList<ProviderReputationSummary>> ListByProviderIdsAsync(IEnumerable<string> providerIds, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<ProviderReputationSummary>>(providerIds
                .Select(id => Items.GetValueOrDefault(id))
                .Where(item => item is not null)
                .Cast<ProviderReputationSummary>()
                .ToArray());

        public Task SaveAsync(ProviderReputationSummary summary, CancellationToken cancellationToken)
        {
            Items[summary.ProviderId] = summary;
            return Task.CompletedTask;
        }
    }
}
