# ADR 0001: Start with a modular monolith

- Status: Accepted
- Date: 2026-12-07

## Context
This handbook's first sample has one bounded capability and no independent team or deployment requirement. Splitting it into network services would add operational complexity without solving a demonstrated problem.

## Decision
Start with a single ASP.NET Core application. Keep application boundaries explicit and isolate infrastructure behind interfaces where that protects business logic or enables meaningful testing.

## Consequences
Local development and deployment remain simple. Extraction remains possible if independent scaling, ownership or deployment becomes a real requirement. The codebase must avoid tightly coupled internal modules.
