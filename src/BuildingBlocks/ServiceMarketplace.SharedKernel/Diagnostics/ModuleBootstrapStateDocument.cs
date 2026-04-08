namespace ServiceMarketplace.SharedKernel.Diagnostics;

public sealed class ModuleBootstrapStateDocument
{
    public string Id { get; set; } = string.Empty;
    public string ModuleName { get; set; } = string.Empty;
    public DateTime BootstrappedUtc { get; set; }
}
