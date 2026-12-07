# EF Core and PostgreSQL

TaskFlow uses EF Core 8 with the Npgsql provider. The provider translates LINQ queries into PostgreSQL SQL and supports migrations and PostgreSQL-native types.

## Persistence boundary

The Application layer defines repository and unit-of-work interfaces. Infrastructure implements them using `TaskFlowDbContext`. API endpoints do not use DbContext directly.

## Migrations

The initial schema migration is in:

`samples/TaskFlow/src/TaskFlow.Infrastructure/Persistence/Migrations/`

Apply migrations deliberately:

~~~bash
dotnet tool install --global dotnet-ef --version 8.0.34

dotnet ef database update \
  --project samples/TaskFlow/src/TaskFlow.Infrastructure/TaskFlow.Infrastructure.csproj \
  --startup-project samples/TaskFlow/src/TaskFlow.Api/TaskFlow.Api.csproj
~~~

The container demo sets `Database__ApplyMigrations=true` for convenience. In production, prefer a controlled deployment step or migration job with reviewed scripts and a dedicated database identity. Avoid running schema changes concurrently from every replica.

## Query considerations

- List queries are ordered, bounded and paginated in the database.
- A count query is separate from the page query; account for consistency requirements if the dataset changes between them.
- The `created_at` index supports the sample's default ordering.
- The outbox index supports finding messages not yet processed. For high volume, consider a partial index on rows where `processed_at IS NULL`, after validating the query plan.

## Connection strings

Use environment variables or a secret manager for non-local environments. Do not commit production credentials. The connection string in appsettings is only a local development default.
