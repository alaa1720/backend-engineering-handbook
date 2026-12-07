# Testing Strategy

Use a test pyramid as a guide, not a rigid ratio.

- **Unit tests:** domain rules and application behavior without network or database dependencies.
- **Integration tests:** HTTP pipeline, serialization, authentication and database behavior.
- **Contract tests:** assumptions between services and external APIs.

A readable test naming convention is `MethodName_StateUnderTest_ExpectedBehavior`.

## Quality checklist
- [ ] Happy paths and invalid input are covered.
- [ ] Not-found and conflict cases are covered.
- [ ] Authorization boundaries are tested.
- [ ] Cancellation and timeout behavior are considered.
- [ ] Tests do not depend on execution order or wall-clock timing.
