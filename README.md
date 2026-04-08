# Service Marketplace

Production-grade service marketplace foundation built with .NET 10, Aspire, Blazor, .NET MAUI, MongoDB, and a payment-first modular architecture.

## Stage 01 status

This stage establishes the foundational solution and runtime bootstrap:

- `ServiceMarketplace.sln` as the main solution entry point.
- Explicit module families: `Identity`, `Parties`, `Marketplace`, `Commerce`, `Notifications`, `Support`, `Compliance`, `Intelligence`.
- Clean Architecture layering for each server-side module: `Domain`, `Application`, `Infrastructure`, `Api`.
- Aspire AppHost orchestration baseline.
- Shared kernel, contracts, structured logging, health checks, request logging, and development authentication foundation.
- Admin, Customer, and Professional Blazor web shells.
- Admin, Customer, and Professional standard .NET MAUI shell projects.
- Worker services for `Notifications`, `Commerce`, and `Intelligence`.
- Automated unit, API foundation, and architecture tests.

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
- `Modules__Commerce__Mongo__CollectionPrefix`

For local smoke tests without MongoDB, set:

```powershell
$env:Testing__SkipMongoBootstrap='true'
```

## Notes

- The Stage 01 default solution now includes the three MAUI projects, and the validated default solution build includes them.
- The MAUI apps are standard .NET MAUI shell projects and are not integrated into Aspire yet.