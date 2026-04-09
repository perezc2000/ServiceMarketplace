using Microsoft.Extensions.Options;
using ServiceMarketplace.Contracts.Security;
using ServiceMarketplace.Identity.Application;
using ServiceMarketplace.Identity.Application.Configuration;
using ServiceMarketplace.Identity.Application.UseCases;
using ServiceMarketplace.Identity.Infrastructure.Persistence;
using ServiceMarketplace.Identity.Infrastructure.Security;
using ServiceMarketplace.Parties.Application.UseCases;
using ServiceMarketplace.Parties.Infrastructure.Persistence;

namespace ServiceMarketplace.Api.Tests;

[TestClass]
public sealed class IdentityAccessWorkflowTests
{
    [TestMethod]
    public async Task ProvisionAccessAccount_Is_Idempotent_For_The_Same_User()
    {
        var accountRepository = new InMemoryAccessAccountRepository();
        var handler = new ProvisionAccessAccountHandler(
            accountRepository,
            new PasswordHasher(),
            new AccessTokenFactory(),
            Options.Create(new IdentityAccessOptions()),
            TimeProvider.System);

        var first = await handler.HandleAsync(new ProvisionAccessAccountCommand("user-1", "customer@example.com", "password-123", [SystemRoles.Customer]), CancellationToken.None);
        var second = await handler.HandleAsync(new ProvisionAccessAccountCommand("user-1", "customer@example.com", "password-123", [SystemRoles.Customer]), CancellationToken.None);
        var persisted = await accountRepository.GetByUserIdAsync("user-1", CancellationToken.None);

        Assert.IsTrue(first.IsSuccess);
        Assert.IsTrue(second.IsSuccess);
        Assert.IsNotNull(persisted);
        Assert.AreEqual(first.Value!.UserId, second.Value!.UserId);
        Assert.AreEqual(first.Value.EmailVerificationToken, second.Value.EmailVerificationToken);
        CollectionAssert.AreEquivalent(new[] { SystemRoles.Customer }, persisted.Roles.ToArray());
    }

    [TestMethod]
    public async Task Login_GetCurrentAccess_And_Authenticator_Return_Consistent_User_Context()
    {
        var accountRepository = new InMemoryAccessAccountRepository();
        var sessionRepository = new InMemoryAccessSessionRepository();
        var options = Options.Create(new IdentityAccessOptions());
        var passwordHasher = new PasswordHasher();
        var tokenFactory = new AccessTokenFactory();
        var provisionHandler = new ProvisionAccessAccountHandler(accountRepository, passwordHasher, tokenFactory, options, TimeProvider.System);
        var loginHandler = new LoginHandler(accountRepository, sessionRepository, passwordHasher, tokenFactory, options, TimeProvider.System);
        var currentHandler = new GetCurrentAccessHandler(accountRepository, sessionRepository, TimeProvider.System);
        var authenticator = new AccessTokenAuthenticator(sessionRepository, accountRepository, TimeProvider.System);

        await provisionHandler.HandleAsync(new ProvisionAccessAccountCommand("user-2", "customer2@example.com", "password-123", [SystemRoles.Customer]), CancellationToken.None);
        var login = await loginHandler.HandleAsync(new LoginCommand("customer2@example.com", "password-123"), CancellationToken.None);
        var current = await currentHandler.HandleAsync(new GetCurrentAccessQuery(login.Value!.AccessToken), CancellationToken.None);
        var currentUser = await authenticator.AuthenticateAsync(login.Value.AccessToken, CancellationToken.None);

        Assert.IsTrue(login.IsSuccess);
        Assert.IsTrue(current.IsSuccess);
        Assert.IsNotNull(currentUser);
        Assert.AreEqual(login.Value.UserId, current.Value!.UserId);
        Assert.AreEqual(login.Value.UserId, currentUser!.UserId);
        CollectionAssert.Contains(currentUser.Roles.ToList(), SystemRoles.Customer);
    }

    [TestMethod]
    public async Task Logout_Revokes_Session_And_Prevents_Further_Refresh()
    {
        var accountRepository = new InMemoryAccessAccountRepository();
        var sessionRepository = new InMemoryAccessSessionRepository();
        var options = Options.Create(new IdentityAccessOptions());
        var passwordHasher = new PasswordHasher();
        var tokenFactory = new AccessTokenFactory();
        var provisionHandler = new ProvisionAccessAccountHandler(accountRepository, passwordHasher, tokenFactory, options, TimeProvider.System);
        var loginHandler = new LoginHandler(accountRepository, sessionRepository, passwordHasher, tokenFactory, options, TimeProvider.System);
        var logoutHandler = new LogoutSessionHandler(sessionRepository, TimeProvider.System);
        var refreshHandler = new RefreshSessionHandler(accountRepository, sessionRepository, tokenFactory, options, TimeProvider.System);

        await provisionHandler.HandleAsync(new ProvisionAccessAccountCommand("user-3", "professional@example.com", "password-123", [SystemRoles.Professional]), CancellationToken.None);
        var login = await loginHandler.HandleAsync(new LoginCommand("professional@example.com", "password-123"), CancellationToken.None);
        var logout = await logoutHandler.HandleAsync(new LogoutSessionCommand(login.Value!.RefreshToken), CancellationToken.None);
        var refresh = await refreshHandler.HandleAsync(new RefreshSessionCommand(login.Value.RefreshToken), CancellationToken.None);

        Assert.IsTrue(login.IsSuccess);
        Assert.IsTrue(logout.IsSuccess);
        Assert.IsTrue(refresh.IsFailure);
        Assert.AreEqual("identity.refresh.invalid", refresh.Error!.Code);
    }

    [TestMethod]
    public async Task RegisterCustomerParty_And_ProvisionAccess_Share_The_Same_User_Id_On_Retry_Safe_Workflow()
    {
        var userRepository = new InMemoryUserRepository();
        var customerRepository = new InMemoryCustomerProfileRepository();
        var registerHandler = new RegisterCustomerPartyHandler(userRepository, customerRepository, TimeProvider.System);
        var accountRepository = new InMemoryAccessAccountRepository();
        var accessHandler = new ProvisionAccessAccountHandler(accountRepository, new PasswordHasher(), new AccessTokenFactory(), Options.Create(new IdentityAccessOptions()), TimeProvider.System);

        var party = await registerHandler.HandleAsync(new RegisterCustomerPartyCommand(
            "workflow@example.com",
            "Workflow Customer",
            new("Workflow Customer", true, false, true, "UTC", Array.Empty<ServiceMarketplace.Contracts.Parties.AddressInput>())),
            CancellationToken.None);

        var access = await accessHandler.HandleAsync(new ProvisionAccessAccountCommand(party.Value!.UserId, "workflow@example.com", "password-123", [SystemRoles.Customer]), CancellationToken.None);
        var retry = await registerHandler.HandleAsync(new RegisterCustomerPartyCommand(
            "workflow@example.com",
            "Workflow Customer",
            new("Workflow Customer", true, false, true, "UTC", Array.Empty<ServiceMarketplace.Contracts.Parties.AddressInput>())),
            CancellationToken.None);

        Assert.IsTrue(party.IsSuccess);
        Assert.IsTrue(access.IsSuccess);
        Assert.IsTrue(retry.IsSuccess);
        Assert.AreEqual(party.Value.UserId, retry.Value!.UserId);
        Assert.AreEqual(party.Value.CustomerProfileId, retry.Value.CustomerProfileId);
    }
}
