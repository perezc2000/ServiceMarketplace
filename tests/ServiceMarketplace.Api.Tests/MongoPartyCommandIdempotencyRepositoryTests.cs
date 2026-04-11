using MongoDB.Driver;
using ServiceMarketplace.Parties.Application.Abstractions;
using ServiceMarketplace.Parties.Infrastructure.Persistence;
using ServiceMarketplace.SharedKernel.Configuration;

namespace ServiceMarketplace.Api.Tests;

[TestClass]
public sealed class MongoPartyCommandIdempotencyRepositoryTests
{
    [TestMethod]
    public async Task MongoPartyCommandIdempotencyRepository_Persists_Records_Across_Repository_Instances()
    {
        const string connectionString = "mongodb://localhost:27017";
        var databaseName = $"ServiceMarketplaceStage041_{Guid.NewGuid():N}";
        var client = new MongoClient(connectionString);
        var database = client.GetDatabase(databaseName);
        var options = new MongoOptions
        {
            ConnectionString = connectionString,
            DatabaseName = databaseName,
            CollectionPrefix = "parties"
        };

        try
        {
            var context = new PartiesMongoContext(database, options);
            var indexRegistration = new PartiesMongoIndexRegistration(context);
            await indexRegistration.ApplyAsync(CancellationToken.None);

            var repository = new MongoPartyCommandIdempotencyRepository(context);
            var startedUtc = DateTime.UtcNow;
            var started = await repository.TryStartAsync("parties.provider_document.upload", "mongo-idem-001", "hash-a", startedUtc, CancellationToken.None);
            await repository.CompleteAsync("parties.provider_document.upload", "mongo-idem-001", PartyCommandIdempotencyState.Succeeded, 200, "{\"value\":{\"id\":\"doc-1\"},\"error\":null}", startedUtc.AddSeconds(1), CancellationToken.None);

            var secondRepository = new MongoPartyCommandIdempotencyRepository(new PartiesMongoContext(database, options));
            var persisted = await secondRepository.GetAsync("parties.provider_document.upload", "mongo-idem-001", CancellationToken.None);
            var duplicateStart = await secondRepository.TryStartAsync("parties.provider_document.upload", "mongo-idem-001", "hash-b", startedUtc.AddSeconds(2), CancellationToken.None);

            Assert.IsTrue(started);
            Assert.IsNotNull(persisted);
            Assert.AreEqual(PartyCommandIdempotencyState.Succeeded, persisted!.State);
            Assert.AreEqual("hash-a", persisted.RequestHash);
            Assert.AreEqual(200, persisted.ResponseStatusCode);
            Assert.IsFalse(duplicateStart);
        }
        finally
        {
            await client.DropDatabaseAsync(databaseName);
        }
    }
}
