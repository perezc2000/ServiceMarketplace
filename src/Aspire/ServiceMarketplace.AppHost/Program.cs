using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

LocalDevelopmentAspireBootstrap.ApplyDefaults();

var builder = DistributedApplication.CreateBuilder(args);

builder.Services.AddLogging(logging =>
{
    logging.ClearProviders();
    logging.AddSimpleConsole(options =>
    {
        options.SingleLine = true;
        options.TimestampFormat = "HH:mm:ss ";
    });
});

var mongo = builder.AddMongoDB("mongodb", port: 27017)
    .WithEndpoint("tcp", endpoint =>
    {
        endpoint.Port = 27017;
        endpoint.TargetPort = 27017;
        endpoint.IsProxied = false;
    })
    .WithContainerName("marketplace-mongo")
    .WithDataVolume("marketplace-mongo-data")
    .WithLifetime(ContainerLifetime.Persistent);

var identityApi = builder.AddProject<Projects.ServiceMarketplace_Identity_Api>("identity-api").WithReference(mongo).WaitFor(mongo);
var partiesApi = builder.AddProject<Projects.ServiceMarketplace_Parties_Api>("parties-api").WithReference(mongo).WaitFor(mongo);
var marketplaceApi = builder.AddProject<Projects.ServiceMarketplace_Marketplace_Api>("marketplace-api").WithReference(mongo).WaitFor(mongo);
var bookingApi = builder.AddProject<Projects.ServiceMarketplace_Booking_Api>("booking-api").WithReference(mongo).WaitFor(mongo);
var reputationApi = builder.AddProject<Projects.ServiceMarketplace_Reputation_Api>("reputation-api").WithReference(mongo).WaitFor(mongo);
var messagingApi = builder.AddProject<Projects.ServiceMarketplace_Messaging_Api>("messaging-api").WithReference(mongo).WaitFor(mongo);
var commerceApi = builder.AddProject<Projects.ServiceMarketplace_Commerce_Api>("commerce-api").WithReference(mongo).WaitFor(mongo);
var notificationsApi = builder.AddProject<Projects.ServiceMarketplace_Notifications_Api>("notifications-api").WithReference(mongo).WaitFor(mongo);
var supportApi = builder.AddProject<Projects.ServiceMarketplace_Support_Api>("support-api").WithReference(mongo).WaitFor(mongo);
var complianceApi = builder.AddProject<Projects.ServiceMarketplace_Compliance_Api>("compliance-api").WithReference(mongo).WaitFor(mongo);
var intelligenceApi = builder.AddProject<Projects.ServiceMarketplace_Intelligence_Api>("intelligence-api").WithReference(mongo).WaitFor(mongo);

marketplaceApi.WithReference(reputationApi);

builder.AddProject<Projects.ServiceMarketplace_Web_Admin>("web-admin")
    .WithReference(identityApi)
    .WithReference(partiesApi)
    .WithReference(marketplaceApi)
    .WithReference(bookingApi)
    .WithReference(messagingApi)
    .WithReference(commerceApi)
    .WithReference(supportApi)
    .WithReference(complianceApi);
    // .WaitFor(identityApi)
    // .WaitFor(partiesApi)
    // .WaitFor(marketplaceApi)
    // .WaitFor(bookingApi)
    // .WaitFor(messagingApi)
    // .WaitFor(commerceApi)
    // .WaitFor(supportApi)
    // .WaitFor(complianceApi);

builder.AddProject<Projects.ServiceMarketplace_Web_Customer>("web-customer")
    .WithReference(identityApi)
    .WithReference(partiesApi)
    .WithReference(marketplaceApi)
    .WithReference(bookingApi)
    .WithReference(reputationApi)
    .WithReference(messagingApi)
    .WithReference(commerceApi)
    .WithReference(notificationsApi);
    // .WaitFor(identityApi)
    // .WaitFor(partiesApi)
    // .WaitFor(marketplaceApi)
    // .WaitFor(bookingApi)
    // .WaitFor(messagingApi)
    // .WaitFor(commerceApi)
    // .WaitFor(supportApi)
    // .WaitFor(complianceApi);

builder.AddProject<Projects.ServiceMarketplace_Web_Professional>("web-professional")
    .WithReference(identityApi)
    .WithReference(partiesApi)
    .WithReference(marketplaceApi)
    .WithReference(bookingApi)
    .WithReference(messagingApi)
    .WithReference(commerceApi)
    .WithReference(notificationsApi);
    // .WaitFor(identityApi)
    // .WaitFor(partiesApi)
    // .WaitFor(marketplaceApi)
    // .WaitFor(bookingApi)
    // .WaitFor(messagingApi)
    // .WaitFor(commerceApi)
    // .WaitFor(supportApi)
    // .WaitFor(complianceApi);

builder.AddProject<Projects.ServiceMarketplace_Notifications_Worker>("notifications-worker").WithReference(mongo).WaitFor(mongo);
builder.AddProject<Projects.ServiceMarketplace_Commerce_Worker>("commerce-worker").WithReference(mongo).WaitFor(mongo);
builder.AddProject<Projects.ServiceMarketplace_Intelligence_Worker>("intelligence-worker").WithReference(mongo).WaitFor(mongo);

builder.Build().Run();
