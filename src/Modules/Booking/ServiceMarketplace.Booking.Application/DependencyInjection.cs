using Microsoft.Extensions.DependencyInjection;
using ServiceMarketplace.Contracts.Booking;
using ServiceMarketplace.Booking.Application.UseCases;

namespace ServiceMarketplace.Booking.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddBookingApplication(this IServiceCollection services)
    {
        services.AddScoped<CreateAcceptedQuoteBookingHandler>();
        services.AddScoped<CreateInstantBookingHandler>();
        services.AddScoped<ListCustomerBookingsHandler>();
        services.AddScoped<GetCustomerBookingDetailHandler>();
        services.AddScoped<GetCustomerBookingReviewContextHandler>();
        services.AddScoped<ConfirmCustomerBookingHandler>();
        services.AddScoped<CancelCustomerBookingHandler>();
        services.AddScoped<RequestCustomerBookingRescheduleHandler>();
        services.AddScoped<AcceptCustomerBookingRescheduleHandler>();
        services.AddScoped<DeclineCustomerBookingRescheduleHandler>();
        services.AddScoped<ListProviderBookingsHandler>();
        services.AddScoped<GetProviderBookingDetailHandler>();
        services.AddScoped<AcceptProviderBookingHandler>();
        services.AddScoped<RejectProviderBookingHandler>();
        services.AddScoped<RequestProviderBookingRescheduleHandler>();
        services.AddScoped<AcceptProviderBookingRescheduleHandler>();
        services.AddScoped<DeclineProviderBookingRescheduleHandler>();
        services.AddScoped<StartProviderBookingHandler>();
        services.AddScoped<UploadProviderBookingEvidenceHandler>();
        services.AddScoped<CompleteProviderBookingHandler>();
        services.AddScoped<ListAdminBookingsHandler>();
        services.AddScoped<GetAdminBookingDetailHandler>();
        services.AddScoped<GetProviderBookingScheduleHandler>();
        services.AddScoped<AcceptedQuoteBookingOrchestrator>();
        services.AddScoped<AcceptedQuoteBookingLookupService>();
        services.AddScoped<IAcceptedQuoteBookingOrchestrator>(sp => sp.GetRequiredService<AcceptedQuoteBookingOrchestrator>());
        services.AddScoped<IAcceptedQuoteBookingLookup>(sp => sp.GetRequiredService<AcceptedQuoteBookingLookupService>());
        return services;
    }
}
