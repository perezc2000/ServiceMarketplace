using System.ComponentModel.DataAnnotations;

namespace ServiceMarketplace.SharedKernel.Configuration;

public sealed class ModuleApiOptions
{
    [Required]
    public string BasePath { get; set; } = string.Empty;
}
