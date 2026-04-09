namespace ServiceMarketplace.SharedKernel.Security;

public interface ICurrentUserAccessor
{
    CurrentUserContext GetCurrentUser();
}
