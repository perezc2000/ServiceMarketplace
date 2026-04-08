using System.ComponentModel.DataAnnotations;

namespace ServiceMarketplace.SharedKernel.Configuration;

public sealed class MongoOptions
{
    [Required]
    public string ConnectionString { get; set; } = string.Empty;

    [Required]
    public string DatabaseName { get; set; } = string.Empty;

    [Required]
    public string CollectionPrefix { get; set; } = string.Empty;
}
