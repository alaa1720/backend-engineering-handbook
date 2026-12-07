# Backend Engineering Handbook

A practical, code-first handbook for building maintainable backend systems with C# and modern .NET. The repository brings together architecture notes, engineering patterns, runnable examples, tests, and technical decision records.

## Focus areas

- Architecture: Clean Architecture, Domain-Driven Design, modular monoliths
- ASP.NET Core: HTTP API design, middleware, validation and error handling
- Data: Entity Framework Core, PostgreSQL, transactions, indexes and migrations
- Distributed systems: messaging, idempotency, retries, outbox and caching
- Security: OAuth 2.0, OpenID Connect, JWT and authorization
- Quality: unit, integration and architecture testing, observability
- Delivery: Docker and GitHub Actions

## Planned structure

~~~text
docs/
  architecture/
  api-design/
  data/
  distributed-systems/
  security/
  testing/
  decisions/
samples/
  TaskFlow/
.github/
  workflows/
~~~

## Engineering principles

1. Keep business rules independent from frameworks and infrastructure.
2. Make boundaries explicit without adding abstractions without a reason.
3. Validate input at the application boundary and enforce invariants in the domain.
4. Design for failure: timeouts, retries, idempotency and observability.
5. Prefer explicit, testable behavior over hidden magic.
6. Measure before optimizing.
7. Document decisions and trade-offs.

## Roadmap

- [x] Initialize repository and define engineering scope
- [ ] Add Clean Architecture reference implementation
- [ ] Add ASP.NET Core sample API with tests
- [ ] Add PostgreSQL and EF Core persistence
- [ ] Add messaging and transactional outbox example
- [ ] Add security and observability examples
- [ ] Add automated CI and contribution guidelines

## License

MIT (to be added with the initial implementation).
