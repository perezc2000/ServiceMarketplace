using Microsoft.Extensions.DependencyInjection;
using ServiceMarketplace.Marketplace.Application.UseCases;

namespace ServiceMarketplace.Marketplace.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddMarketplaceApplication(this IServiceCollection services)
    {
        services.AddScoped<ListPublicServiceCategoriesHandler>();
        services.AddScoped<ListAdminServiceCategoriesHandler>();
        services.AddScoped<CreateServiceCategoryHandler>();
        services.AddScoped<UpdateServiceCategoryHandler>();
        services.AddScoped<SetServiceCategoryActivationHandler>();
        services.AddScoped<ListCurrentProviderOfferingsHandler>();
        services.AddScoped<CreateServiceOfferingHandler>();
        services.AddScoped<UpdateServiceOfferingHandler>();
        services.AddScoped<ChangeServiceOfferingStatusHandler>();
        services.AddScoped<SearchServiceOfferingsHandler>();
        services.AddScoped<GetInstantBookingOfferingSnapshotHandler>();
        services.AddScoped<GetMarketplaceProviderPublicProfileHandler>();
        services.AddScoped<CreateCustomerQuoteRequestHandler>();
        services.AddScoped<ListCustomerQuoteRequestsHandler>();
        services.AddScoped<CancelCustomerQuoteRequestHandler>();
        services.AddScoped<GetCustomerQuoteComparisonHandler>();
        services.AddScoped<AcceptCustomerQuoteHandler>();
        services.AddScoped<ListProviderQuoteInboxHandler>();
        services.AddScoped<SubmitProviderQuoteHandler>();
        return services;
    }
}
