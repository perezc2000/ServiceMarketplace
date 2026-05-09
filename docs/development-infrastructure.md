# Development Infrastructure

## Canonical Aspire MongoDB

Aspire is the only authorized local infrastructure entrypoint for this solution.
MongoDB must be started through the AppHost:

```powershell
aspire run --project .\src\Aspire\ServiceMarketplace.AppHost\ServiceMarketplace.AppHost.csproj
```

Canonical MongoDB topology:

- Container: `marketplace-mongo`
- Host port: `27017`
- Container port: `27017`
- Expected mapping: `127.0.0.1:27017->27017/tcp`
- Database: `ServiceMarketplace`
- Data volume: `marketplace-mongo-data`

The AppHost MongoDB resource must remain configured as:

```csharp
builder.AddMongoDB("mongodb", port: 27017)
    .WithEndpoint("tcp", endpoint =>
    {
        endpoint.Port = 27017;
        endpoint.TargetPort = 27017;
        endpoint.IsProxied = false;
    })
    .WithContainerName("marketplace-mongo")
    .WithDataVolume("marketplace-mongo-data")
    .WithLifetime(ContainerLifetime.Persistent);
```

Root and demo accounts are persisted in the canonical `marketplace-mongo` container and `ServiceMarketplace` database only.
Do not treat any other MongoDB container or database as the runtime source of truth.

## Guardrails

Do not perform these actions unless explicitly approved:

- `docker run mongo`
- create alternate MongoDB containers
- validate runtime state against generated `mongodb-*` containers
- use non-canonical MongoDB databases as runtime source of truth
- delete containers or volumes without a backup
- run destructive restore commands against `ServiceMarketplace`

Preserved historical containers:

- `marketplace-mongo-legacy`
- `marketplace-mongo-aspire-old`

These containers are intentionally preserved for backup or migration diagnostics. They must not be used as the runtime source of truth.

The temporary import database `ServiceMarketplaceLegacyImport` is preserved for inspection only. It must not be treated as runtime source of truth.

No future validation should target `marketplace-mongo-legacy`, `marketplace-mongo-aspire-old`, or generated `mongodb-*` containers unless explicitly performing backup or migration diagnostics.

## Verification

Verify the canonical container:

```powershell
docker ps --filter "name=marketplace-mongo"
```

Connect to the canonical database:

```powershell
docker exec marketplace-mongo mongosh --quiet ServiceMarketplace
```

If MongoDB authentication is enabled, use credentials from the Aspire connection string or container environment. Do not commit local credentials to source control.

Verify the persisted root/demo identities:

- `root@servicemarketplace.local`
- `customer.demo@servicemarketplace.local`
- `professional.demo@servicemarketplace.local`
- `admin.demo@servicemarketplace.local`

Expected bootstrap counts:

- `expectedAccounts: 4`
- `expectedParties: 4`
- `expectedIdempotency: 4`
