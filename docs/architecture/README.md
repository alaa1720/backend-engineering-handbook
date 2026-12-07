# Architecture and Dependency Boundaries

The core rule is that source dependencies point toward business policy, not toward implementation details.

~~~text
API / Presentation ---> Application ---> Domain
Infrastructure     ---> Application ---> Domain
~~~

- **Domain:** entities, value objects, invariants and domain behavior. No ASP.NET Core or EF Core dependency.
- **Application:** use cases and ports required by those use cases.
- **Infrastructure:** adapters for persistence, messaging and external services.
- **API:** HTTP concerns, transport validation and response mapping.

Do not introduce projects or abstractions simply to match a diagram. Use boundaries when they isolate changing concerns or protect business rules.

## Modular monolith first

For one team and one deployment, a modular monolith often avoids premature distributed-systems complexity. Keep modules isolated through explicit contracts and clear data ownership. Extract a service when independent deployment, scaling or team ownership justifies its operational cost.

Further reading: [Microsoft architecture guidance](https://learn.microsoft.com/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures).
