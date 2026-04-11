using ServiceMarketplace.Identity.Infrastructure.Persistence;

namespace ServiceMarketplace.Api.Tests;

[TestClass]
public sealed class IdentityMongoSchemaTests
{
    [TestMethod]
    public void Access_Account_Token_Indexes_Use_Partial_Filters_For_Nullable_Tokens()
    {
        var accountIndexes = IdentityMongoSchema.BuildAccessAccountIndexes().ToArray();
        var emailVerificationIndex = accountIndexes.Single(index => index.Options.Name == "ux_identity_access_accounts_email_verification_token");
        var passwordResetIndex = accountIndexes.Single(index => index.Options.Name == "ux_identity_access_accounts_password_reset_token");

        Assert.IsNotNull(emailVerificationIndex.Options.PartialFilterExpression);
        Assert.IsNotNull(passwordResetIndex.Options.PartialFilterExpression);
    }
}
