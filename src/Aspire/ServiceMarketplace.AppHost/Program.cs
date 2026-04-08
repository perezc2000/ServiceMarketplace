using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;

var builder = DistributedApplication.CreateBuilder(args);

var mongo = builder.AddMongoDB("mongodb")
    .WithLifetime(ContainerLifetime.Persistent);

var identityApi = builder.AddProject("identity-api", "..\\..\\Modules\\Identity\\ServiceMarketplace.Identity.Api\\ServiceMarketplace.Identity.Api.csproj").WithReference(mongo).WaitFor(mongo);
var partiesApi = builder.AddProject("parties-api", "..\\..\\Modules\\Parties\\ServiceMarketplace.Parties.Api\\ServiceMarketplace.Parties.Api.csproj").WithReference(mongo).WaitFor(mongo);
var marketplaceApi = builder.AddProject("marketplace-api", "..\\..\\Modules\\Marketplace\\ServiceMarketplace.Marketplace.Api\\ServiceMarketplace.Marketplace.Api.csproj").WithReference(mongo).WaitFor(mongo);
var messagingApi = builder.AddProject("messaging-api", "..\\..\\Modules\\Messaging\\ServiceMarketplace.Messaging.Api\\ServiceMarketplace.Messaging.Api.csproj").WithReference(mongo).WaitFor(mongo);
var commerceApi = builder.AddProject("commerce-api", "..\\..\\Modules\\Commerce\\ServiceMarketplace.Commerce.Api\\ServiceMarketplace.Commerce.Api.csproj").WithReference(mongo).WaitFor(mongo);
var notificationsApi = builder.AddProject("notifications-api", "..\\..\\Modules\\Notifications\\ServiceMarketplace.Notifications.Api\\ServiceMarketplace.Notifications.Api.csproj").WithReference(mongo).WaitFor(mongo);
var supportApi = builder.AddProject("support-api", "..\\..\\Modules\\Support\\ServiceMarketplace.Support.Api\\ServiceMarketplace.Support.Api.csproj").WithReference(mongo).WaitFor(mongo);
var complianceApi = builder.AddProject("compliance-api", "..\\..\\Modules\\Compliance\\ServiceMarketplace.Compliance.Api\\ServiceMarketplace.Compliance.Api.csproj").WithReference(mongo).WaitFor(mongo);
var intelligenceApi = builder.AddProject("intelligence-api", "..\\..\\Modules\\Intelligence\\ServiceMarketplace.Intelligence.Api\\ServiceMarketplace.Intelligence.Api.csproj").WithReference(mongo).WaitFor(mongo);

builder.AddProject("web-admin", "..\\..\\Apps\\ServiceMarketplace.Web.Admin\\ServiceMarketplace.Web.Admin.csproj")
    .WithReference(identityApi)
    .WithReference(partiesApi)
    .WithReference(marketplaceApi)
    .WithReference(messagingApi)
    .WithReference(commerceApi)
    .WithReference(supportApi)
    .WithReference(complianceApi);

builder.AddProject("web-customer", "..\\..\\Apps\\ServiceMarketplace.Web.Customer\\ServiceMarketplace.Web.Customer.csproj")
    .WithReference(identityApi)
    .WithReference(partiesApi)
    .WithReference(marketplaceApi)
    .WithReference(messagingApi)
    .WithReference(commerceApi)
    .WithReference(notificationsApi);

builder.AddProject("web-professional", "..\\..\\Apps\\ServiceMarketplace.Web.Professional\\ServiceMarketplace.Web.Professional.csproj")
    .WithReference(identityApi)
    .WithReference(partiesApi)
    .WithReference(marketplaceApi)
    .WithReference(messagingApi)
    .WithReference(commerceApi)
    .WithReference(notificationsApi);

builder.AddProject("notifications-worker", "..\\..\\Workers\\ServiceMarketplace.Notifications.Worker\\ServiceMarketplace.Notifications.Worker.csproj").WithReference(mongo).WaitFor(mongo);
builder.AddProject("commerce-worker", "..\\..\\Workers\\ServiceMarketplace.Commerce.Worker\\ServiceMarketplace.Commerce.Worker.csproj").WithReference(mongo).WaitFor(mongo);
builder.AddProject("intelligence-worker", "..\\..\\Workers\\ServiceMarketplace.Intelligence.Worker\\ServiceMarketplace.Intelligence.Worker.csproj").WithReference(mongo).WaitFor(mongo);

builder.Build().Run();
