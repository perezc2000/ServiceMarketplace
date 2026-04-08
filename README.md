# Service Marketplace

Production-grade service marketplace foundation built with .NET 10, Aspire, Blazor, .NET MAUI, MongoDB, and a payment-first modular architecture.

## Stage 02 status

The repository now includes:

- `ServiceMarketplace.sln` as the single solution entry point.
- Explicit module families: `Identity`, `Parties`, `Marketplace`, `Messaging`, `Commerce`, `Notifications`, `Support`, `Compliance`, `Intelligence`.
- Clean Architecture layering for each server-side module: `Domain`, `Application`, `Infrastructure`, `Api`.
- Core Stage 02 aggregates, value objects, repository contracts, MongoDB documents, collection schemas, and index registrations for the marketplace core.
- `User`, `CustomerProfile`, and `ProviderProfile` owned by `Parties`; `Identity` remains an access-only foundation boundary.
- Standalone `Messaging` persistence for conversation threads and message streams.
- Shared primitives in `ServiceMarketplace.SharedKernel` for `Money` and `UtcDateTimeRange`.
- Admin, Customer, and Professional Blazor web shells.
- Admin, Customer, and Professional standard .NET MAUI shell projects.
- Worker services for `Notifications`, `Commerce`, and `Intelligence`.
- Automated shared-kernel, API foundation, architecture, and core-domain tests.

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
- Stage 02 intentionally focuses on domain, persistence, and repository design rather than UI features.
