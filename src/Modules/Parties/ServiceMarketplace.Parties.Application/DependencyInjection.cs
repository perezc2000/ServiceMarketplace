using Microsoft.Extensions.DependencyInjection;
using ServiceMarketplace.Parties.Application.UseCases;

namespace ServiceMarketplace.Parties.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddPartiesApplication(this IServiceCollection services)
    {
        services.AddScoped<RegisterCustomerPartyHandler>();
        services.AddScoped<RegisterProviderPartyHandler>();
        services.AddScoped<BootstrapAdminPartyHandler>();
        services.AddScoped<UpdateCustomerProfileHandler>();
        services.AddScoped<UpdateProviderProfileHandler>();
        services.AddScoped<GetUserPartyProfileHandler>();
        services.AddScoped<GetCurrentUserPartyProfileHandler>();
        services.AddScoped<GetCurrentProviderOnboardingHandler>();
        services.AddScoped<PartiesIdempotentCommandExecutor>();
        services.AddScoped<SubmitProviderDocumentHandler>();
        services.AddScoped<SubmitProviderForReviewHandler>();
        services.AddScoped<ListPendingProviderReviewsHandler>();
        services.AddScoped<GetProviderReviewSubmissionHandler>();
        services.AddScoped<ReviewProviderVerificationHandler>();
        services.AddScoped<GetProviderPublicProfileHandler>();
        return services;
    }
}