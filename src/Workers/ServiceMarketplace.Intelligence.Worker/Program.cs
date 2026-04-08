using ServiceMarketplace.Intelligence.Worker;
using ServiceMarketplace.Intelligence.Application;
using ServiceMarketplace.Intelligence.Infrastructure;
using ServiceMarketplace.ServiceDefaults.Hosting;

var builder = Host.CreateApplicationBuilder(args);

builder.AddServiceMarketplaceWorkerDefaults();
builder.Services.AddIntelligenceApplication();
builder.Services.AddIntelligenceInfrastructure(builder.Configuration);
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
