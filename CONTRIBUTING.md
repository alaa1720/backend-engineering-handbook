# Contributing

Thanks for helping improve this handbook.

## Principles
- Explain the problem and the trade-offs behind a proposed solution.
- Prefer small, runnable examples over large snippets without context.
- Keep code formatted and add tests when behavior changes.
- Never commit passwords, tokens, connection strings or private data.

## Local validation

From `samples/TaskFlow`:

~~~bash
dotnet restore TaskFlow.sln
dotnet build TaskFlow.sln --configuration Release
dotnet test TaskFlow.sln --configuration Release
~~~

Use focused commit messages such as `docs: explain idempotency`, `feat: add task filtering` and `test: cover duplicate completion`.
