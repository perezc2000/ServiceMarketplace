namespace ServiceMarketplace.SharedKernel.Diagnostics;

public sealed record ModuleBootstrapState(string ModuleName, bool IndexesApplied, DateTime BootstrappedUtc);
