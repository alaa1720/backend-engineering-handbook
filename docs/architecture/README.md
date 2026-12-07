# Architecture

## The dependency rule

Dependencies point inward:

~~~text
API / Presentation ---> Application ---> Domain
Infrastructure     ---> Application ---> Domain
~~~

- **Domain** owns business concepts, invariants and behavior. It should not depend on ASP.NET Core, EF Core or external services.
- **Application** coordinates use cases and defines ports needed by those use cases.
- **Infrastructure** implements ports: database access, messaging and external clients.
- **API** translates HTTP requests into application calls and application results into HTTP responses.

TaskFlow implements these boundaries as separate projects. This is a useful teaching and growth structure, not a requirement to split every small application into four projects.

## Use-case flow

1. The API binds the HTTP request and handles transport-level validation.
2. The Application service coordinates the use case through interfaces.
3. The Domain aggregate enforces business invariants.
4. Infrastructure persists changes and implements external adapters.
5. The API maps the result into an intentional HTTP response.

## Modular monolith first

A modular monolith is often a strong starting point when one team owns the product and independent deployment is not yet required. Keep modules isolated through explicit contracts and clear data ownership. Extract a service only when operational or organizational constraints justify the cost.

## Common failure modes

- Business rules hidden in controllers or persistence entities.
- Infrastructure types leaking into domain contracts.
- Generic repositories that hide useful database capabilities.
- Too many projects and abstractions before the domain is understood.
- Circular dependencies between modules.

## Further reading

- [Microsoft: Common web application architectures](https://learn.microsoft.com/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures)
- [Microsoft: DDD-oriented microservices](https://learn.microsoft.com/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/)
