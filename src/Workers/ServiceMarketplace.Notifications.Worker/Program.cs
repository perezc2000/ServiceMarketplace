using ServiceMarketplace.Notifications.Worker;
using ServiceMarketplace.Notifications.Application;
using ServiceMarketplace.Notifications.Infrastructure;
using ServiceMarketplace.ServiceDefaults.Hosting;

var builder = Host.CreateApplicationBuilder(args);

builder.AddServiceMarketplaceWorkerDefaults();
builder.Services.AddNotificationsApplication();
builder.Services.AddNotificationsInfrastructure(builder.Configuration);
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
