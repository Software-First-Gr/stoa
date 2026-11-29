# stoa

**A .NET API template that enforces its own architecture.**

`dotnet new stoa` gives you a layered .NET 11 API that builds, runs and passes 86 tests on the first try, with the rules written down as tests, so the structure still holds after the busy sprint.

```bash
dotnet new install SoftwareFirst.Stoa.Templates
dotnet new stoa -n Shop
cd Shop
dotnet run --project src/Shop.AppHost      # PostgreSQL + API + Aspire dashboard
npx no-qa-team                             # every test suite in one dashboard
```

You need the .NET 11 SDK and Docker. Made by [Software First](https://softwarefirst.gr).

## What you get

```
src/
  Shop.Domain           aggregates and their rules; no packages, no EF, no HTTP
  Shop.Application      one folder per feature: command or query, validator, handler
  Shop.Infrastructure   EF Core + PostgreSQL, migrations, password hashing
  Shop.Api              minimal API endpoints, ProblemDetails, bearer-token sign-in
  Shop.Common           results and enums shared by every layer
  Shop.AppHost          Aspire: one command runs everything
  Shop.ServiceDefaults  OpenTelemetry, health checks, resilience
tests/
  Domain.UnitTests  Application.UnitTests  Architecture.Tests  Api.FunctionalTests
```

[Switchboard](https://github.com/Software-First-Gr/Switchboard) for commands and queries, FluentValidation, Mapster, EF Core with Npgsql, xunit v3 with Shouldly and NSubstitute, Testcontainers. One package version for the whole solution (`Directory.Packages.props`), warnings as errors.

## What makes it different

There are many clean-architecture templates. This one checks itself.

1. **Architecture tests.** Domain references nothing but Common. Application never touches Infrastructure. Every command has a validator, every request returns a result, every handler is sealed. Break one and a test goes red.
2. **An access matrix for the API.** One table says who may call which endpoint, written from what the product owner said. One test per persona calls every endpoint and lists every difference at once. A new endpoint with no entry fails the build: *ask who should call it.* The pattern comes from [no-qa-team](https://github.com/Software-First-Gr/no-qa-team).
3. **Real tests out of the box.** Domain rules without a database; use cases through HTTP against a real PostgreSQL; two customers racing for the last seat, and only one wins. `npx no-qa-team` runs it all, Release build, coverage gates included.
4. **Ready for AI assistants.** `AGENTS.md` teaches the conventions, and the Claude Code plugin in this repo adds `/stoa:add-feature`: it asks who may call the new endpoint, then writes the domain rule, command, validator, endpoint, migration, matrix entry and tests, and runs every suite.

## The sample

By default you get a small Reservations feature: staff create time slots with a capacity, customers book seats and cancel up to 24 hours before. It is there to show where each piece goes:

| Rule | Where it lives |
|---|---|
| Capacity, one booking per customer, cancellation cutoff | `Domain/Aggregates/SlotAggregate/Slot.Logic.cs` |
| Input shape (party size 1 to 8, end after start) | `Application/Features/.../...Validator` |
| Two bookings for the last seat | a row version on the slot, raced in a functional test |
| Someone else's reservation is "not found" | the query and the aggregate, checked by the access matrix |
| Only staff create slots | the endpoint's policy, checked by the access matrix |

`dotnet new stoa -n Shop --sample false` gives the same solution without it: sign-in, users, the tests and the matrix, ready for your first feature.

## Claude Code plugin

```
/plugin marketplace add Software-First-Gr/stoa
/plugin install stoa@software-first-stoa
```

- `/stoa:new` checks your tools, creates the solution and runs every suite.
- `/stoa:add-feature` adds a feature the house way, end to end.

## Docs

- [AGENTS.md](template/AGENTS.md): the conventions and the checklist for a new feature.
- [docs/why.md](template/docs/why.md): the reason behind each rule.

## Working on the template

The solution in `template/` is a normal, buildable solution. `StoaSample=false` builds it the way `--sample false` generates it:

```bash
cd template && npx no-qa-team run complete                      # with the sample
StoaSample=false dotnet build && StoaSample=false dotnet test   # without
./tools/verify.sh                                               # pack, install, generate both ways, run every suite
```

## Licence

MIT. Made by [Software First](https://softwarefirst.gr).
