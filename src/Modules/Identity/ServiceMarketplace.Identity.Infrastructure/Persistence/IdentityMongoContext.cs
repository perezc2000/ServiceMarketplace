using MongoDB.Driver;
using ServiceMarketplace.SharedKernel.Configuration;

namespace ServiceMarketplace.Identity.Infrastructure.Persistence;

public sealed class IdentityMongoContext
{
    public IdentityMongoContext(IMongoDatabase database, MongoOptions options)
    {
        Database = database;
        Options = options;
    }

    public IMongoDatabase Database { get; }
    public MongoOptions Options { get; }
}
