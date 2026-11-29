# Working in StoaApp

Conventions for anyone changing this code: people and AI assistants. The build enforces most of them (warnings are errors, banned APIs, architecture tests), so breaking one shows up as a red build, not a review comment.

## Layers

- **Domain** holds the rules. Aggregates live in `Aggregates/<Name>Aggregate/`: state in `<Name>.cs`, rules in the partial `<Name>.Logic.cs`, errors in `<Name>Errors.cs`. No public setters; state changes through methods that check the rules. References Common only, and no packages.
- **Application** holds the use cases, one folder per feature: `Features/<Feature>/Commands/<Action>/` and `Features/<Feature>/Queries/<Question>/`. One file per request with its record, validator and handler. Handlers load the aggregate root, call its method, save. If a handler grows an `if` about business rules, the rule belongs in the aggregate.
- **Infrastructure** implements the abstractions (`IAppDbContext`, `IPasswordHasher`) and holds EF configurations and migrations.
- **Api** maps HTTP to requests and results to status codes, via `ToHttp()`. No rules here.

## Rules

- Requests are named `...Command` (changes something) or `...Query` (only reads), and return `Result` or `Result<T>`.
- Every command has a FluentValidator. The validator checks the input's shape; the aggregate checks the rules again.
- Business failures are `Error`s, not exceptions. Pick the kind that matches the answer: `Validation` (400), `NotFound` (404), `Conflict` (409), `Forbidden` (403), `Unauthorized` (401).
- Someone else's record is `NotFound`, never `Forbidden`: "forbidden" confirms it exists.
- Time comes from the injected `TimeProvider`. `DateTime.Now`, `DateTimeOffset.UtcNow` and friends are banned (BannedSymbols.txt).
- Ids are `Guid.CreateVersion7()`, made in code. Configure them as `ValueGeneratedNever()` in EF.
- Enums are `En`-prefixed and travel as names in JSON.
- Mapster for straight shapes (`ProjectToType`); a hand-written `Select` when a shape joins aggregates.
- Endpoints are closed by default (fallback policy). Public ones say `AllowAnonymous()`; role-restricted ones name a policy.
- XML doc comments explain *why*, not what the signature already says.

## Tests

- Names: `Method_Scenario_Expectation`. xunit v3, Shouldly, NSubstitute.
- Domain rules: unit tests in `tests/Domain.UnitTests`, no mocks needed.
- Use cases: through HTTP in `tests/Api.FunctionalTests`, against a real PostgreSQL. Start tests that change data with `await app.ResetAsync()`.
- Sign in through `app.SignedInAs("ana")`, which uses the real token endpoint. Never add a test-only login.
- Pass `TestContext.Current.CancellationToken` to async calls.

## Adding a feature (checklist)

1. Domain: add or extend the aggregate; the rule and its errors; unit tests for every rule, including the refusals.
2. Application: `Features/<Feature>/Commands|Queries/<Name>/<Name>Command.cs` with record, validator, handler. If it is a new aggregate root, add a `DbSet` to `IAppDbContext` and `AppDbContext`.
3. Infrastructure: an `IEntityTypeConfiguration` for new entities, then a migration.
4. Api: map the endpoint in `Endpoints/<Feature>Endpoints.cs`, with `RequireAuthorization(...)` or `AllowAnonymous()`.
5. Access matrix: add the endpoint to `ApiAccessMatrix.Spec` (ask who may call it, do not copy it from the code) and a visit to `Visits()`. The inventory test fails until you do.
6. Functional tests for the happy path and each refusal.
7. `npx no-qa-team run complete`: everything green.
