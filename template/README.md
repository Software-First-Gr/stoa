# StoaApp

A layered .NET 11 API, made with [stoa](https://github.com/Software-First-Gr/stoa).

## Run it

You need the .NET 11 SDK and Docker.

```bash
dotnet run --project src/StoaApp.AppHost
```

The Aspire dashboard opens with PostgreSQL, the API and every trace. In Development the API applies its migrations and adds three demo users (password `stoa-demo`): `ana` and `ben` are customers, `sam` is staff.

```bash
# sign in (the API's URL is on the Aspire dashboard)
curl -s -X POST http://localhost:5280/api/auth/token -H 'Content-Type: application/json' \
  -d '{"userName":"ana","password":"stoa-demo"}'
```

The OpenAPI document is at `/openapi/v1.json` in Development.

**"DNX could not restore or run aspire.cli"?** Aspire starts the AppHost through `dnx`, which needs .NET 10 or later. If you have an older .NET install too (for example in `/usr/local/share/dotnet`), the `dnx` found first on your `PATH` may belong to it. Put the .NET 11 install first on your `PATH`, or install the Aspire CLI and use `aspire run` instead.

## Test it

```bash
npx no-qa-team            # dashboard with every suite (or double-click RunTests.command on a Mac)
npx no-qa-team run fast   # domain, application and architecture tests, in seconds
dotnet test               # plain dotnet test works too
```

| Suite | What it proves |
|---|---|
| Domain | The business rules, with no database. Coverage gate. |
| Application | Validators, the validation behavior, the mappings. |
| Architecture | The layers point the right way; every command has a validator; every request returns a result. |
| API, end to end | Real HTTP, real sign-in, real PostgreSQL (Testcontainers). Coverage gate on Application. |
| Access matrix | Every persona calls every endpoint; every difference from the spec is listed at once. |

## Where things go

```
src/
  StoaApp.Common          results and En-prefixed enums, used everywhere
  StoaApp.Domain          aggregates and their rules; no packages, no EF, no HTTP
  StoaApp.Application     one folder per feature: commands, queries, validators, handlers
  StoaApp.Infrastructure  EF Core + PostgreSQL, migrations, password hashing
  StoaApp.Api             minimal API endpoints: request in, command out, result to status code
  StoaApp.AppHost         Aspire: run everything with one command
  StoaApp.ServiceDefaults telemetry, health checks, resilience
tests/
  Domain.UnitTests  Application.UnitTests  Architecture.Tests  Api.FunctionalTests
```

[AGENTS.md](AGENTS.md) has the conventions and the steps for adding a feature (for people and AI assistants alike). [docs/why.md](docs/why.md) has the reason behind each rule.

## Migrations

```bash
dotnet tool restore
dotnet ef migrations add <Name> -p src/StoaApp.Infrastructure -s src/StoaApp.Infrastructure -o Persistence/Migrations
```

Production applies migrations as a deploy step (`dotnet ef migrations bundle`), never at startup.
