# Service Marketplace

Production-grade service marketplace foundation built with .NET 10, Aspire, Blazor, .NET MAUI, MongoDB, and a payment-first modular architecture.

## Stage 03 status

The repository now includes:

- `ServiceMarketplace.sln` as the single solution entry point.
- Explicit module families: `Identity`, `Parties`, `Marketplace`, `Messaging`, `Commerce`, `Notifications`, `Support`, `Compliance`, `Intelligence`.
- Clean Architecture layering for each server-side module: `Domain`, `Application`, `Infrastructure`, `Api`.
- Core Stage 02 aggregates, value objects, repository contracts, MongoDB documents, collection schemas, and index registrations for the marketplace core.
- Stage 03 access-control workflows for customer registration, provider registration, admin bootstrap, login, logout, email verification requests, password reset foundation, current-user lookup, profile update entry points, and role assignment.
- `User`, `CustomerProfile`, and `ProviderProfile` owned by `Parties`; `Identity` remains an access-only boundary for credentials, sessions, roles, claims, and permissions.
- Standalone `Messaging` persistence for conversation threads and message streams.
- Shared primitives in `ServiceMarketplace.SharedKernel` for `Money` and `UtcDateTimeRange`.
- Admin, Customer, and Professional Blazor web shells with role-protected auth pages.
- Admin, Customer, and Professional standard .NET MAUI shell projects with mobile auth foundation for sign-in, sign-out, and session-aware access.
- Worker services for `Notifications`, `Commerce`, and `Intelligence`.
- Automated shared-kernel, API/service workflow, architecture, and core-domain tests.

## Build

```powershell
$env:DOTNET_CLI_HOME="$PWD/.dotnetcli"
$env:HOME=$env:DOTNET_CLI_HOME
dotnet build ServiceMarketplace.sln -m:1 -nr:false -p:UseSharedCompilation=false
```

## Run Aspire

```powershell
$env:DOTNET_CLI_HOME="$PWD/.dotnetcli"
$env:HOME=$env:DOTNET_CLI_HOME
dotnet run --project src/Aspire/ServiceMarketplace.AppHost/ServiceMarketplace.AppHost.csproj
```

## Run Identity API directly

```powershell
$env:DOTNET_CLI_HOME="$PWD/.dotnetcli"
$env:HOME=$env:DOTNET_CLI_HOME
$env:Testing__SkipMongoBootstrap='true'
dotnet run --no-build --project src/Modules/Identity/ServiceMarketplace.Identity.Api/ServiceMarketplace.Identity.Api.csproj --urls http://127.0.0.1:5091
```

## Run customer web shell directly

```powershell
$env:DOTNET_CLI_HOME="$PWD/.dotnetcli"
$env:HOME=$env:DOTNET_CLI_HOME
dotnet run --no-build --project src/Apps/ServiceMarketplace.Web.Customer/ServiceMarketplace.Web.Customer.csproj --urls http://127.0.0.1:5092
```

## Run tests

```powershell
$env:DOTNET_CLI_HOME="$PWD/.dotnetcli"
$env:HOME=$env:DOTNET_CLI_HOME
dotnet test ServiceMarketplace.sln --no-build -m:1 -nr:false -p:UseSharedCompilation=false
```

## MongoDB configuration

The server-side APIs and workers default to `mongodb://localhost:27017` and the `ServiceMarketplace` database.

You can override them with standard configuration keys such as:

- `ConnectionStrings__mongodb`
- `Modules__Identity__Mongo__DatabaseName`
- `Modules__Identity__Mongo__CollectionPrefix`
- `Modules__Parties__Mongo__DatabaseName`
- `Modules__Parties__Mongo__CollectionPrefix`
- `Modules__Marketplace__Mongo__CollectionPrefix`
- `Modules__Messaging__Mongo__CollectionPrefix`
- `Modules__Commerce__Mongo__CollectionPrefix`
- `Modules__Notifications__Mongo__CollectionPrefix`
- `Modules__Compliance__Mongo__CollectionPrefix`
- `Modules__Identity__Access__AdminBootstrapSecret`

For local smoke tests without MongoDB, set:

```powershell
$env:Testing__SkipMongoBootstrap='true'
```

To start MongoDB locally with Docker:

```powershell
docker run --name servicemarketplace-mongo -p 27017:27017 -d mongo:8.0
```

## Notes

- MongoDB indexes are created automatically on API and worker startup through each module's `IMongoIndexRegistration` implementation.
- The MAUI apps are standard .NET MAUI shell projects and are not integrated into Aspire yet.
- Mobile auth is a Stage 03 foundation for sign-in and session-aware route access; full mobile registration/bootstrap UX can expand in later stages without changing module ownership.
- Stage 03 keeps `Identity` access-only and uses `Parties` as the source of truth for business actors and profiles.
