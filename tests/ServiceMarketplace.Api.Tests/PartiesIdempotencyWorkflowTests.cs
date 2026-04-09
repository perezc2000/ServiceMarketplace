using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using ServiceMarketplace.Contracts.Identity;
using ServiceMarketplace.Contracts.Parties;
using ServiceMarketplace.Contracts.Security;
using ServiceMarketplace.Identity.Application.Configuration;
using ServiceMarketplace.Identity.Application.UseCases;
using ServiceMarketplace.Identity.Infrastructure.Persistence;
using ServiceMarketplace.Identity.Infrastructure.Security;
using ServiceMarketplace.Parties.Api.Composition;
using ServiceMarketplace.Parties.Application.UseCases;
using ServiceMarketplace.Parties.Infrastructure.Persistence;

namespace ServiceMarketplace.Api.Tests;

[TestClass]
public sealed class PartiesIdempotencyWorkflowTests
{
    [TestMethod]
    public async Task RegisterCustomerAsync_WithSameIdempotencyKey_ReplaysStableResult()
    {
        var dependencies = CreateDependencies();
        var request = new RegisterCustomerRequest(
            "stable.customer@example.com",
            "password-123",
            "Stable Customer",
            "customer-idem-001");

        var first = await dependencies.Orchestrator.RegisterCustomerAsync(request, CancellationToken.None);
        var second = await dependencies.Orchestrator.RegisterCustomerAsync(request, CancellationToken.None);
        var persistedUser = await dependencies.UserRepository.GetByNormalizedEmailAsync("STABLE.CUSTOMER@EXAMPLE.COM", CancellationToken.None);
        var persistedProfile = await dependencies.CustomerProfileRepository.GetByUserIdAsync(first.Value!.UserId, CancellationToken.None);
        var persistedAccess = await dependencies.AccessAccountRepository.GetByUserIdAsync(first.Value.UserId, CancellationToken.None);

        Assert.IsTrue(first.IsSuccess);
        Assert.IsTrue(second.IsSuccess);
        Assert.AreEqual(first.StatusCode, second.StatusCode);
        Assert.AreEqual(first.Value.UserId, second.Value!.UserId);
        Assert.AreEqual(first.Value.CustomerProfileId, second.Value.CustomerProfileId);
        Assert.IsNotNull(persistedUser);
        Assert.IsNotNull(persistedProfile);
        Assert.IsNotNull(persistedAccess);
        CollectionAssert.Contains(persistedAccess.Roles.ToList(), SystemRoles.Customer);
    }

    [TestMethod]
    public async Task RegisterCustomerAsync_WithSameIdempotencyKeyAndDifferentPayload_ReturnsConflict()
    {
        var dependencies = CreateDependencies();
        var first = await dependencies.Orchestrator.RegisterCustomerAsync(
            new RegisterCustomerRequest("conflict.customer@example.com", "password-123", "Original Customer", "customer-idem-002"),
            CancellationToken.None);

        var replay = await dependencies.Orchestrator.RegisterCustomerAsync(
            new RegisterCustomerRequest("conflict.customer@example.com", "password-123", "Updated Customer", "customer-idem-002"),
            CancellationToken.None);

        Assert.IsTrue(first.IsSuccess);
        Assert.IsFalse(replay.IsSuccess);
        Assert.AreEqual(StatusCodes.Status409Conflict, replay.StatusCode);
        Assert.AreEqual("parties.idempotency.conflict", replay.Error!.Code);
    }

    [TestMethod]
    public async Task BootstrapAdminAsync_WithSameIdempotencyKey_ReplaysStableResult()
    {
        var dependencies = CreateDependencies();
        var request = new BootstrapAdminRequest(
            "admin@example.com",
            "password-123",
            "Platform Admin",
            "stage03-local-admin-secret",
            "admin-idem-001");

        var first = await dependencies.Orchestrator.BootstrapAdminAsync(request, CancellationToken.None);
        var second = await dependencies.Orchestrator.BootstrapAdminAsync(request, CancellationToken.None);
        var persistedAccess = await dependencies.AccessAccountRepository.GetByUserIdAsync(first.Value!.UserId, CancellationToken.None);

        Assert.IsTrue(first.IsSuccess);
        Assert.IsTrue(second.IsSuccess);
        Assert.AreEqual(first.Value.UserId, second.Value!.UserId);
        Assert.IsNotNull(persistedAccess);
        CollectionAssert.Contains(persistedAccess.Roles.ToList(), SystemRoles.PlatformAdmin);
    }

    private static PartyAccessTestDependencies CreateDependencies()
    {
        var userRepository = new InMemoryUserRepository();
        var customerProfileRepository = new InMemoryCustomerProfileRepository();
        var providerProfileRepository = new InMemoryProviderProfileRepository();
        var idempotencyRepository = new InMemoryPartyCommandIdempotencyRepository();
        var accessAccountRepository = new InMemoryAccessAccountRepository();
        var registerCustomerHandler = new RegisterCustomerPartyHandler(userRepository, customerProfileRepository, TimeProvider.System);
        var registerProviderHandler = new RegisterProviderPartyHandler(userRepository, providerProfileRepository, TimeProvider.System);
        var bootstrapAdminHandler = new BootstrapAdminPartyHandler(userRepository, TimeProvider.System);
        var provisionAccessHandler = new ProvisionAccessAccountHandler(
            accessAccountRepository,
            new PasswordHasher(),
            new AccessTokenFactory(),
            Options.Create(new IdentityAccessOptions()),
            TimeProvider.System);

        var orchestrator = new PartyAccessOrchestrator(
            userRepository,
            providerProfileRepository,
            idempotencyRepository,
            registerCustomerHandler,
            registerProviderHandler,
            bootstrapAdminHandler,
            provisionAccessHandler,
            Options.Create(new IdentityAccessOptions()),
            TimeProvider.System);

        return new PartyAccessTestDependencies(orchestrator, userRepository, customerProfileRepository, accessAccountRepository);
    }

    private sealed record PartyAccessTestDependencies(
        PartyAccessOrchestrator Orchestrator,
        InMemoryUserRepository UserRepository,
        InMemoryCustomerProfileRepository CustomerProfileRepository,
        InMemoryAccessAccountRepository AccessAccountRepository);
}

