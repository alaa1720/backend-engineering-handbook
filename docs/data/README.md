# Data and Persistence

- Model important constraints in the database as well as in application code.
- Keep transactions short and define their business boundary.
- Select only required columns and page in the database.
- Watch for N+1 queries; inspect generated SQL and query plans.
- Use asynchronous I/O and propagate cancellation tokens.
- Apply schema changes through reviewed, repeatable migrations.

## EF Core
Use `AsNoTracking` for read-only queries when tracking is unnecessary. Project to DTOs instead of loading large object graphs. Treat DbContext as a short-lived unit of work and never share one instance across concurrent operations.

## Indexes
Indexes trade write/storage cost for read performance. Design them from real predicates and ordering, then validate with query plans. Composite index column order matters.

## External side effects
A database transaction cannot ordinarily make a database write and a broker publish atomic. When both must be reliable, consider the transactional outbox pattern.
