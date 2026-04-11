# Service Marketplace

Production-grade service marketplace foundation built with .NET 10, Aspire, Blazor, .NET MAUI, MongoDB, and a payment-first modular architecture.

## Stage 04.2.1 status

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
- `ServiceMarketplace.SharedUI` as the cross-host Razor Class Library for reusable onboarding/review UI, auth shells, trust badges, search/cards, dialogs, payment/booking summaries, and shared feedback states.
- Syncfusion as the official reusable UI component baseline with Fluent 2 theme assets wired into the shared host direction.

## Validation scope

Current validation is intentionally split between build-time and runtime checks.

- Runtime validated:
  - `ServiceMarketplace.Web.Customer` `/login`
- Build validated:
  - `ServiceMarketplace.AppHost`
  - `ServiceMarketplace.Web.Admin`
  - `ServiceMarketplace.Web.Customer`
  - `ServiceMarketplace.Web.Professional`
  - `ServiceMarketplace.Mobile.Admin` on `net10.0-windows10.0.19041.0`
  - `ServiceMarketplace.Mobile.Customer` on `net10.0-windows10.0.19041.0`
  - `ServiceMarketplace.Mobile.Professional` on `net10.0-windows10.0.19041.0`
- Automated validation:
  - architecture tests
  - SharedUI component tests
  - API tests
  - core-domain tests
  - shared-kernel tests

The MAUI hosts have not been runtime validated on Android/iOS in this repository pass, and the web/admin/professional hosts were validated at build level rather than end-to-end runtime level.

## SharedUI governance

All new Razor UI work must be classified before implementation as one of:

1. Host-specific page
2. Shared feature component
3. Shared primitive/presentational component

If a new Razor artifact has real cross-host reuse potential, it must be evaluated for `ServiceMarketplace.SharedUI` placement first instead of being created only inside a Web or MAUI app. Host apps keep routes, shell composition, navigation, auth/session ownership, and API orchestration. `ServiceMarketplace.SharedUI` may contain only reusable rendering, shared styles, presentational models, and host-agnostic feature UI composition.

## Syncfusion baseline

`ServiceMarketplace.SharedUI` is the official source of truth for reusable Razor UI. From Stage 04.2 onward, all newly introduced reusable UI is Syncfusion-based and aligned to the Fluent 2 theme direction.

- Register Syncfusion through `AddServiceMarketplaceSharedUi(...)` in each host.
- Prefer the `SyncfusionLicenseKey` environment variable for the real license key.
- Use `Syncfusion:LicenseKey` only as a configuration fallback.
- Keep real license values out of source control.
- Web hosts keep placeholder `Syncfusion` sections in `appsettings.json`; production should use environment configuration.
- Shared design tokens and density rules live in `ServiceMarketplace.SharedUI/wwwroot/styles/fluent2-baseline.css` and `ServiceMarketplace.SharedUI/Theme/ServiceMarketplaceDesignSystem.cs`.

Repository-wide policy:

- new reusable Razor UI must use Syncfusion
- new MudBlazor or `MudBlazor.Extensions` usage is not allowed in any app or shared project
- host projects may keep host-specific wrappers, but they must not introduce a second reusable component framework

## SharedUI migration backlog

### Remaining reusable surfaces outside SharedUI

- web registration pages:
  - `src/Apps/ServiceMarketplace.Web.Customer/Components/Pages/Register.razor`
  - `src/Apps/ServiceMarketplace.Web.Professional/Components/Pages/Register.razor`
- admin bootstrap page:
  - `src/Apps/ServiceMarketplace.Web.Admin/Components/Pages/Bootstrap.razor`
- account and home summary surfaces:
  - `src/Apps/ServiceMarketplace.Web.Admin/Components/Pages/Account.razor`
  - `src/Apps/ServiceMarketplace.Web.Admin/Components/Pages/Home.razor`
  - `src/Apps/ServiceMarketplace.Web.Customer/Components/Pages/Account.razor`
  - `src/Apps/ServiceMarketplace.Web.Customer/Components/Pages/Home.razor`
  - `src/Apps/ServiceMarketplace.Web.Professional/Components/Pages/Account.razor`
  - `src/Apps/ServiceMarketplace.Web.Professional/Components/Pages/Home.razor`
  - `src/Apps/ServiceMarketplace.Mobile.Admin/Components/Pages/Account.razor`
  - `src/Apps/ServiceMarketplace.Mobile.Admin/Components/Pages/Home.razor`
  - `src/Apps/ServiceMarketplace.Mobile.Customer/Components/Pages/Account.razor`
  - `src/Apps/ServiceMarketplace.Mobile.Customer/Components/Pages/Home.razor`
  - `src/Apps/ServiceMarketplace.Mobile.Professional/Components/Pages/Account.razor`
  - `src/Apps/ServiceMarketplace.Mobile.Professional/Components/Pages/Home.razor`
- error/forbidden/not-found shells:
  - web and mobile page variants still exist as host-local primitives

### Deliberately excluded from migration in this pass

- routes and shell containers:
  - they remain host-owned by design
- host-specific page titles, navigation, and session redirects:
  - they are wrapper responsibilities, not SharedUI responsibilities
- web form post endpoints and mobile `EditForm` submission wiring:
  - shared login shell was consolidated, but submission mechanics stay host-specific
- MAUI layout/safe-area and web browser composition concerns:
  - they remain in each host app

### Next prioritized migration wave

1. Auth registration and bootstrap forms
2. Account/home summary cards and dashboard sections
3. Shared error/empty/forbidden/not-found primitives
4. Search result grids, quote review cards, booking detail cards, and payment detail panels as those flows expand

### Known UI debt

- registration/bootstrap forms still duplicate structure across host pages
- account/home pages still contain host-local summary markup that should converge on shared cards
- error/not-found/forbidden states are not yet standardized across all hosts
- MAUI runtime validation remains behind build-level validation on Windows only
- runtime smoke coverage exists only for `Web.Customer` in this pass

## Build

```powershell
$env:DOTNET_CLI_HOME="$PWD/.dotnetcli"
$env:HOME=$env:DOTNET_CLI_HOME
dotnet build src/Aspire/ServiceMarketplace.AppHost/ServiceMarketplace.AppHost.csproj --no-restore -m:1 -nr:false -p:UseSharedCompilation=false
dotnet build src/Apps/ServiceMarketplace.Web.Admin/ServiceMarketplace.Web.Admin.csproj --no-restore -m:1 -nr:false -p:UseSharedCompilation=false
dotnet build src/Apps/ServiceMarketplace.Web.Customer/ServiceMarketplace.Web.Customer.csproj --no-restore -m:1 -nr:false -p:UseSharedCompilation=false
dotnet build src/Apps/ServiceMarketplace.Web.Professional/ServiceMarketplace.Web.Professional.csproj --no-restore -m:1 -nr:false -p:UseSharedCompilation=false
dotnet build src/Apps/ServiceMarketplace.Mobile.Admin/ServiceMarketplace.Mobile.Admin.csproj --no-restore -f net10.0-windows10.0.19041.0 -m:1 -nr:false -p:UseSharedCompilation=false
dotnet build src/Apps/ServiceMarketplace.Mobile.Customer/ServiceMarketplace.Mobile.Customer.csproj --no-restore -f net10.0-windows10.0.19041.0 -m:1 -nr:false -p:UseSharedCompilation=false
dotnet build src/Apps/ServiceMarketplace.Mobile.Professional/ServiceMarketplace.Mobile.Professional.csproj --no-restore -f net10.0-windows10.0.19041.0 -m:1 -nr:false -p:UseSharedCompilation=false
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
dotnet test tests/ServiceMarketplace.SharedUI.Tests/ServiceMarketplace.SharedUI.Tests.csproj -m:1 -nr:false -p:UseSharedCompilation=false
dotnet test tests/ServiceMarketplace.ArchitectureTests/ServiceMarketplace.ArchitectureTests.csproj -m:1 -nr:false -p:UseSharedCompilation=false
dotnet test tests/ServiceMarketplace.Api.Tests/ServiceMarketplace.Api.Tests.csproj -m:1 -nr:false -p:UseSharedCompilation=false
dotnet test tests/ServiceMarketplace.CoreDomain.Tests/ServiceMarketplace.CoreDomain.Tests.csproj -m:1 -nr:false -p:UseSharedCompilation=false
dotnet test tests/ServiceMarketplace.SharedKernel.Tests/ServiceMarketplace.SharedKernel.Tests.csproj -m:1 -nr:false -p:UseSharedCompilation=false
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
