using ServiceMarketplace.Contracts.Messaging;
using ServiceMarketplace.Messaging.Application.Abstractions;
using ServiceMarketplace.Messaging.Application.UseCases;
using ServiceMarketplace.Messaging.Domain;

namespace ServiceMarketplace.Api.Tests;

[TestClass]
public sealed class MessagingConversationApplicationTests
{
    [TestMethod]
    public async Task EnsureConversationThreadHandler_ReusesExistingThread_WhenParticipantsMatch()
    {
        var repository = new InMemoryConversationThreadRepository();
        var createdUtc = DateTime.SpecifyKind(new DateTime(2026, 4, 12, 10, 0, 0), DateTimeKind.Utc);
        var existing = ConversationThread.Create(
            "thread-1",
            "quote-request-provider",
            "request-1:provider-1",
            ["user-customer-1", "user-provider-1"],
            createdUtc).Value!;
        await repository.SaveAsync(existing, CancellationToken.None);

        var handler = new EnsureConversationThreadHandler(repository, new FrozenTimeProvider(createdUtc.AddMinutes(5)));
        var result = await handler.HandleAsync(
            new EnsureConversationThreadCommand(
                "user-customer-1",
                new EnsureConversationThreadRequest("quote-request-provider", "request-1:provider-1", ["user-provider-1", "user-customer-1"])),
            CancellationToken.None);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual("thread-1", result.Value!.ThreadId);
        Assert.AreEqual(1, repository.Count);
    }

    [TestMethod]
    public async Task EnsureConversationThreadHandler_RejectsParticipantMismatch_ForExistingThread()
    {
        var repository = new InMemoryConversationThreadRepository();
        var createdUtc = DateTime.SpecifyKind(new DateTime(2026, 4, 12, 10, 0, 0), DateTimeKind.Utc);
        var existing = ConversationThread.Create(
            "thread-1",
            "quote-request-provider",
            "request-1:provider-1",
            ["user-customer-1", "user-provider-1"],
            createdUtc).Value!;
        await repository.SaveAsync(existing, CancellationToken.None);

        var handler = new EnsureConversationThreadHandler(repository, new FrozenTimeProvider(createdUtc.AddMinutes(5)));
        var result = await handler.HandleAsync(
            new EnsureConversationThreadCommand(
                "user-customer-1",
                new EnsureConversationThreadRequest("quote-request-provider", "request-1:provider-1", ["user-customer-1", "user-provider-1", "user-observer-1"])),
            CancellationToken.None);

        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual("messaging.conversation_thread.conflict", result.Error!.Code);
    }

    [TestMethod]
    public async Task EnsureConversationThreadHandler_RejectsCurrentUser_WhenExistingThreadExcludesThem()
    {
        var repository = new InMemoryConversationThreadRepository();
        var createdUtc = DateTime.SpecifyKind(new DateTime(2026, 4, 12, 10, 0, 0), DateTimeKind.Utc);
        var existing = ConversationThread.Create(
            "thread-1",
            "quote-request-provider",
            "request-1:provider-1",
            ["user-customer-1", "user-provider-1"],
            createdUtc).Value!;
        await repository.SaveAsync(existing, CancellationToken.None);

        var handler = new EnsureConversationThreadHandler(repository, new FrozenTimeProvider(createdUtc.AddMinutes(5)));
        var result = await handler.HandleAsync(
            new EnsureConversationThreadCommand(
                "user-observer-1",
                new EnsureConversationThreadRequest("quote-request-provider", "request-1:provider-1", ["user-observer-1", "user-provider-1"])),
            CancellationToken.None);

        Assert.IsTrue(result.IsFailure);
        Assert.AreEqual("messaging.conversation_thread.forbidden", result.Error!.Code);
    }

    private sealed class FrozenTimeProvider(DateTime utcNow) : TimeProvider
    {
        private readonly DateTimeOffset now = new(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc));
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class InMemoryConversationThreadRepository : IConversationThreadRepository
    {
        private readonly Dictionary<string, ConversationThread> threads = new(StringComparer.OrdinalIgnoreCase);
        public int Count => threads.Count;

        public Task<ConversationThread?> GetByIdAsync(string threadId, CancellationToken cancellationToken)
            => Task.FromResult(threads.GetValueOrDefault(threadId));

        public Task<ConversationThread?> GetByRelatedEntityAsync(string relatedEntityType, string relatedEntityId, CancellationToken cancellationToken)
            => Task.FromResult(threads.Values.FirstOrDefault(thread =>
                string.Equals(thread.RelatedEntityType, relatedEntityType, StringComparison.OrdinalIgnoreCase)
                && string.Equals(thread.RelatedEntityId, relatedEntityId, StringComparison.OrdinalIgnoreCase)));

        public Task<IReadOnlyList<ConversationThread>> ListForParticipantAsync(string participantId, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<ConversationThread>>(threads.Values.Where(thread => thread.ParticipantIds.Contains(participantId, StringComparer.OrdinalIgnoreCase)).ToArray());

        public Task SaveAsync(ConversationThread thread, CancellationToken cancellationToken)
        {
            threads[thread.Id] = thread;
            return Task.CompletedTask;
        }
    }
}
