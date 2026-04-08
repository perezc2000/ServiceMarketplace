namespace ServiceMarketplace.SharedKernel.Startup;

public interface IMongoIndexRegistration
{
    Task ApplyAsync(CancellationToken cancellationToken);
}
