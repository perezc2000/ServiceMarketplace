using MongoDB.Driver;
using ServiceMarketplace.SharedKernel.Diagnostics;

namespace ServiceMarketplace.Identity.Infrastructure.Persistence;

public static class IdentityMongoSchema
{
    public static string BootstrapState(string prefix) => $"{prefix}_bootstrap_state";

    public static CreateIndexModel<ModuleBootstrapStateDocument> BuildBootstrapStateIndex(string prefix) =>
        new(Builders<ModuleBootstrapStateDocument>.IndexKeys.Ascending(document => document.ModuleName), new CreateIndexOptions { Unique = true, Name = $"ux_{prefix}_bootstrap_state_module_name" });
}
