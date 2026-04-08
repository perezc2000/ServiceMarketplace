using ServiceMarketplace.Commerce.Worker;
using ServiceMarketplace.Commerce.Application;
using ServiceMarketplace.Commerce.Infrastructure;
using ServiceMarketplace.ServiceDefaults.Hosting;

var builder = Host.CreateApplicationBuilder(args);

builder.AddServiceMarketplaceWorkerDefaults();
builder.Services.AddCommerceApplication();
builder.Services.AddCommerceInfrastructure(builder.Configuration);
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
