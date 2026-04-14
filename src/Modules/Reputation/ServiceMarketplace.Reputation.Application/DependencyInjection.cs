using Microsoft.Extensions.DependencyInjection;
using ServiceMarketplace.Reputation.Application.UseCases;

namespace ServiceMarketplace.Reputation.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddReputationApplication(this IServiceCollection services)
    {
        services.AddScoped<GetCustomerBookingReviewContextHandler>();
        services.AddScoped<SubmitCustomerBookingReviewHandler>();
        services.AddScoped<GetProviderReputationSummaryHandler>();
        services.AddScoped<QueryProviderReputationSummariesHandler>();
        services.AddScoped<FilterProvidersByMinimumRatingHandler>();
        services.AddScoped<ListProviderPublicReviewsHandler>();
        return services;
    }
}
