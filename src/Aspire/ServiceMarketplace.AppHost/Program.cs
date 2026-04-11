var builder = DistributedApplication.CreateBuilder(args);

var mongo = builder.AddMongoDB("mongodb")
    .WithLifetime(ContainerLifetime.Persistent);

var identityApi = builder.AddProject<Projects.ServiceMarketplace_Identity_Api>("identity-api").WithReference(mongo).WaitFor(mongo);
var partiesApi = builder.AddProject<Projects.ServiceMarketplace_Parties_Api>("parties-api").WithReference(mongo).WaitFor(mongo);
var marketplaceApi = builder.AddProject<Projects.ServiceMarketplace_Marketplace_Api>("marketplace-api").WithReference(mongo).WaitFor(mongo);
var messagingApi = builder.AddProject<Projects.ServiceMarketplace_Messaging_Api>("messaging-api").WithReference(mongo).WaitFor(mongo);
var commerceApi = builder.AddProject<Projects.ServiceMarketplace_Commerce_Api>("commerce-api").WithReference(mongo).WaitFor(mongo);
var notificationsApi = builder.AddProject<Projects.ServiceMarketplace_Notifications_Api>("notifications-api").WithReference(mongo).WaitFor(mongo);
var supportApi = builder.AddProject<Projects.ServiceMarketplace_Support_Api>("support-api").WithReference(mongo).WaitFor(mongo);
var complianceApi = builder.AddProject<Projects.ServiceMarketplace_Compliance_Api>("compliance-api").WithReference(mongo).WaitFor(mongo);
var intelligenceApi = builder.AddProject<Projects.ServiceMarketplace_Intelligence_Api>("intelligence-api").WithReference(mongo).WaitFor(mongo);

builder.AddProject("web-admin", "Project.ServiceMarketplace_Web_Admin")
    .WithReference(identityApi)
    .WithReference(partiesApi)
    .WithReference(marketplaceApi)
    .WithReference(messagingApi)
    .WithReference(commerceApi)
    .WithReference(supportApi)
    .WithReference(complianceApi);

builder.AddProject("web-customer", "Project.ServiceMarketplace_Web_Customer")
    .WithReference(identityApi)
    .WithReference(partiesApi)
    .WithReference(marketplaceApi)
    .WithReference(messagingApi)
    .WithReference(commerceApi)
    .WithReference(notificationsApi);

builder.AddProject("web-professional", "Project.ServiceMarketplace_Web_Professional")
    .WithReference(identityApi)
    .WithReference(partiesApi)
    .WithReference(marketplaceApi)
    .WithReference(messagingApi)
    .WithReference(commerceApi)
    .WithReference(notificationsApi);

builder.AddProject("notifications-worker", "Project.ServiceMarketplace_Notifications_Worker").WithReference(mongo).WaitFor(mongo);
builder.AddProject("commerce-worker", "Project.ServiceMarketplace_Commerce_Worker").WithReference(mongo).WaitFor(mongo);
builder.AddProject("intelligence-worker", "Project.ServiceMarketplace_Intelligence_Worker").WithReference(mongo).WaitFor(mongo);

builder.Build().Run();
