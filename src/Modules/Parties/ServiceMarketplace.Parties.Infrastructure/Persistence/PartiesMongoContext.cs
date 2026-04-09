using MongoDB.Driver;
using ServiceMarketplace.SharedKernel.Configuration;

namespace ServiceMarketplace.Parties.Infrastructure.Persistence;

public sealed class PartiesMongoContext
{
    public PartiesMongoContext(IMongoDatabase database, MongoOptions options)
    {
        Database = database;
        Options = options;
    }

    public IMongoDatabase Database { get; }
    public MongoOptions Options { get; }
}
