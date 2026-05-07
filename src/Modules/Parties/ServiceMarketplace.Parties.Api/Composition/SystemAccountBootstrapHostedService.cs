using Microsoft.Extensions.Options;
using ServiceMarketplace.Contracts.Parties;
using ServiceMarketplace.SharedKernel.Results;

namespace ServiceMarketplace.Parties.Api.Composition;

public sealed class SystemAccountBootstrapHostedService(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    IHostEnvironment environment,
    ILogger<SystemAccountBootstrapHostedService> logger)
    : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var orchestrator = scope.ServiceProvider.GetRequiredService<PartyAccessOrchestrator>();
        var identityOptions = scope.ServiceProvider.GetRequiredService<IOptions<ServiceMarketplace.Identity.Application.Configuration.IdentityAccessOptions>>().Value;

        await BootstrapRootAsync(orchestrator, identityOptions.AdminBootstrapSecret, cancellationToken);
        await BootstrapDemoUsersAsync(orchestrator, identityOptions.AdminBootstrapSecret, cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private async Task BootstrapRootAsync(PartyAccessOrchestrator orchestrator, string bootstrapSecret, CancellationToken cancellationToken)
    {
        if (!ReadBoolean("SystemBootstrap:Root:Enabled", true))
        {
            logger.LogInformation("System root account bootstrap is disabled by configuration.");
            return;
        }

        var password = ReadValue("SystemBootstrap:Root:Password")
            ?? (environment.IsDevelopment() ? "RootAdmin123!" : null);

        if (string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException("System root account bootstrap requires SystemBootstrap:Root:Password outside Development.");
        }

        if (string.IsNullOrWhiteSpace(bootstrapSecret))
        {
            throw new InvalidOperationException("System root account bootstrap requires Modules:Identity:Access:AdminBootstrapSecret.");
        }

        var request = new BootstrapAdminRequest(
            ReadValue("SystemBootstrap:Root:Email") ?? "root@servicemarketplace.local",
            password,
            ReadValue("SystemBootstrap:Root:DisplayName") ?? "System Root",
            bootstrapSecret,
            "system-root-bootstrap-v1");

        await BootstrapAdminAccountAsync(orchestrator, request, "root", required: true, cancellationToken);
    }

    private async Task BootstrapDemoUsersAsync(PartyAccessOrchestrator orchestrator, string bootstrapSecret, CancellationToken cancellationToken)
    {
        if (!ReadBoolean("SystemBootstrap:DemoUsers:Enabled", environment.IsDevelopment()))
        {
            logger.LogInformation("Development demo account bootstrap is disabled by configuration.");
            return;
        }

        await BootstrapCustomerDemoAsync(orchestrator, cancellationToken);
        await BootstrapProfessionalDemoAsync(orchestrator, cancellationToken);

        var adminPassword = ReadValue("SystemBootstrap:DemoUsers:Admin:Password") ?? "DemoAdmin123!";
        var adminRequest = new BootstrapAdminRequest(
            ReadValue("SystemBootstrap:DemoUsers:Admin:Email") ?? "admin.demo@servicemarketplace.local",
            adminPassword,
            ReadValue("SystemBootstrap:DemoUsers:Admin:DisplayName") ?? "Demo Admin",
            bootstrapSecret,
            "demo-admin-bootstrap-v1");

        await BootstrapAdminAccountAsync(orchestrator, adminRequest, "demo admin", required: false, cancellationToken);
    }

    private async Task BootstrapCustomerDemoAsync(PartyAccessOrchestrator orchestrator, CancellationToken cancellationToken)
    {
        var request = new RegisterCustomerRequest(
            ReadValue("SystemBootstrap:DemoUsers:Customer:Email") ?? "customer.demo@servicemarketplace.local",
            ReadValue("SystemBootstrap:DemoUsers:Customer:Password") ?? "DemoCustomer123!",
            ReadValue("SystemBootstrap:DemoUsers:Customer:DisplayName") ?? "Demo Customer",
            "demo-customer-bootstrap-v1");

        var result = await orchestrator.RegisterCustomerAsync(request, cancellationToken);
        LogBootstrapResult("demo customer", result);
    }

    private async Task BootstrapProfessionalDemoAsync(PartyAccessOrchestrator orchestrator, CancellationToken cancellationToken)
    {
        var request = new RegisterProviderRequest(
            ReadValue("SystemBootstrap:DemoUsers:Professional:Email") ?? "professional.demo@servicemarketplace.local",
            ReadValue("SystemBootstrap:DemoUsers:Professional:Password") ?? "DemoProfessional123!",
            ReadValue("SystemBootstrap:DemoUsers:Professional:DisplayName") ?? "Demo Professional",
            ReadValue("SystemBootstrap:DemoUsers:Professional:PublicSlug") ?? "demo-professional",
            ReadValue("SystemBootstrap:DemoUsers:Professional:PublicDisplayName") ?? "Demo Professional Services",
            ReadValue("SystemBootstrap:DemoUsers:Professional:LegalBusinessName") ?? "Demo Professional Services LLC",
            ReadValue("SystemBootstrap:DemoUsers:Professional:TaxResidenceCountryCode") ?? "US",
            ReadValue("SystemBootstrap:DemoUsers:Professional:BusinessType") ?? "SoleProprietor",
            "demo-professional-bootstrap-v1");

        var result = await orchestrator.RegisterProviderAsync(request, cancellationToken);
        LogBootstrapResult("demo professional", result);
    }

    private async Task BootstrapAdminAccountAsync(
        PartyAccessOrchestrator orchestrator,
        BootstrapAdminRequest request,
        string accountLabel,
        bool required,
        CancellationToken cancellationToken)
    {
        var result = await orchestrator.BootstrapAdminAsync(request, cancellationToken);
        LogBootstrapResult(accountLabel, result, required);
    }

    private void LogBootstrapResult(string accountLabel, ApiOperationResult<PartyProfileResponse> result, bool required = false)
    {
        if (result.IsSuccess)
        {
            logger.LogInformation("System account bootstrap ensured {AccountLabel} account {Email}.", accountLabel, result.Value!.Email);
            return;
        }

        if (IsAlreadyProvisioned(result.Error))
        {
            logger.LogInformation("System account bootstrap skipped {AccountLabel}; account already exists.", accountLabel);
            return;
        }

        logger.LogError("System account bootstrap failed for {AccountLabel}: {Code} - {Message}", accountLabel, result.Error!.Code, result.Error.Message);
        if (required)
        {
            throw new InvalidOperationException($"System account bootstrap failed for {accountLabel}: {result.Error.Code} - {result.Error.Message}");
        }
    }

    private string? ReadValue(string key)
    {
        var value = configuration[key];
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private bool ReadBoolean(string key, bool fallback)
        => bool.TryParse(configuration[key], out var value) ? value : fallback;

    private static bool IsAlreadyProvisioned(Error? error)
        => error is not null && error.Code.EndsWith("email_in_use", StringComparison.OrdinalIgnoreCase);
}
