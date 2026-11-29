---
name: add-feature
description: Add a feature to a stoa solution the house way - domain rule with its errors and unit tests, command or query with validator and handler, EF configuration and migration, endpoint with its authorization, access-matrix entry, functional tests - then run every suite. Use when the user asks to add an endpoint, use case, command, query, entity or feature to a solution made with dotnet new stoa.
---

# Add a feature to a stoa solution

Read the solution's `AGENTS.md` first; it is the source of truth for names and rules. Then work through these steps in order and keep the user informed in one line per step.

## 0. Pin down the feature

Before writing code, get answers to these, from the user if the request does not say:

- What changes or what is read? Which aggregate owns it, or is it a new one?
- The rules: what must be true, and what is refused (each refusal becomes an `Error` with a stable code and a test).
- **Who may call it**: anonymous, customers, staff, or "own records only". Ask; never infer it from existing endpoints. This answer goes into the access matrix as the spec.

## 1. Domain

- New aggregate: `src/<App>.Domain/Aggregates/<Name>Aggregate/` with `<Name>.cs` (state, private setters, private EF constructor), `<Name>.Logic.cs` (static `Create(...)` and methods returning `Result`), `<Name>Errors.cs`.
- Existing aggregate: add the method to its `.Logic.cs` and the errors to its `Errors` class.
- Time comes in as a `DateTimeOffset now` parameter; ids as `Guid` parameters made by the caller with `Guid.CreateVersion7()`.
- Unit tests in `tests/Domain.UnitTests/Aggregates/<Name>Aggregate/`: one per rule and one per refusal, named `Method_Scenario_Expectation`.

## 2. Application

- `src/<App>.Application/Features/<Feature>/Commands/<Action>/<Action>Command.cs` or `.../Queries/<Question>/<Question>Query.cs`: the record (`IRequest<Result>` or `IRequest<Result<T>>`), a `...Validator` for every command, and a sealed handler.
- The handler loads the root (with `Include` for children it changes), calls the domain method, saves, and maps `DbUpdateConcurrencyException` to a conflict if the aggregate has a row version.
- New aggregate root: add a `DbSet` to `IAppDbContext` and `AppDbContext`.
- Queries: `AsNoTracking()`, Mapster `ProjectToType` for straight shapes (register it in `MappingConfig`), a hand-written `Select` when joining.
- Validator tests in `tests/Application.UnitTests/Features/<Feature>/`.

## 3. Infrastructure

- `Persistence/Configurations/<Name>Configuration.cs`: table name, `ValueGeneratedNever()` on the id, max lengths, enums as strings, indexes for what queries filter on.
- Migration:
  ```bash
  dotnet tool restore
  dotnet ef migrations add <Name> -p src/<App>.Infrastructure -s src/<App>.Infrastructure -o Persistence/Migrations
  ```
  Read the generated migration before keeping it.

## 4. Api

- `src/<App>.Api/Endpoints/<Feature>Endpoints.cs` with a `Map<Feature>Endpoints` extension, called from `Program.cs`. One line per endpoint: send the request, `ToHttp()` or `ToCreated(...)`.
- Authorization from step 0: `.AllowAnonymous()`, `.RequireAuthorization(Policies.Staff)`, `.RequireAuthorization(Policies.Customer)`, or `.RequireAuthorization()` plus an ownership check in the query or the aggregate (someone else's record answers `NotFound`).

## 5. Access matrix

In `tests/Api.FunctionalTests/Access/ApiAccessMatrix.cs`:

- Add the endpoint to `Spec` with the audience from step 0.
- Add a visit to `Visits()` with a concrete URL and body; for own-record endpoints, one visit per owner (`Owner: Persona.CustomerA`, `Persona.CustomerB`), with ids from `DemoData`. Add demo records to `DemoData` if needed.
- Never change the spec to make a failing run pass. A difference is either a bug (fix it, or pin it in `KnownGaps` with the reason) or a spec mistake (confirm with the user first).

## 6. Functional tests

In `tests/Api.FunctionalTests/`: the happy path and each refusal through HTTP, checking status codes and error codes. Start with `await app.ResetAsync()`; sign in with `app.SignedInAs("ana")`.

## 7. Prove it

Run `npx no-qa-team run complete`. Report the result line. If anything fails, fix it and run again; do not call the feature done while a suite is red.
