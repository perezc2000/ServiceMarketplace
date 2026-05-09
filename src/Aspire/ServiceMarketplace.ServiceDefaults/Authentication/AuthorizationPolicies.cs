using ServiceMarketplace.Contracts.Security;

namespace ServiceMarketplace.ServiceDefaults.Authentication;

public static class AuthorizationPolicies
{
    public const string AuthenticatedUser = "AuthenticatedUser";
    public const string AdminAccess = "AdminAccess";
    public const string CustomerAccess = "CustomerAccess";
    public const string ProfessionalAccess = "ProfessionalAccess";

    public static IReadOnlyDictionary<string, string[]> RequiredRoles { get; } = new Dictionary<string, string[]>
    {
        [AuthenticatedUser] = [],
        [AdminAccess] = [SystemRoles.PlatformAdmin, SystemRoles.SupportAgent, SystemRoles.Moderator, SystemRoles.FinanceOperator],
        [CustomerAccess] = [SystemRoles.Customer, SystemRoles.PlatformAdmin],
        [ProfessionalAccess] = [SystemRoles.Professional, SystemRoles.ProviderManager, SystemRoles.PlatformAdmin]
    };
}
