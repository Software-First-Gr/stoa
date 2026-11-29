---
name: new
description: Create a new layered .NET 11 API solution with the stoa template (Domain, Application, Infrastructure, Api, Aspire with PostgreSQL, tests and an access matrix), then build and test it. Use when the user wants to start a new .NET API, backend or service with stoa or "the house layout".
---

# Start a solution with stoa

1. Check the tools: `dotnet --list-sdks` must show an 11.x SDK; `docker info` must answer (Aspire and the end-to-end tests need it). If either is missing, say which and how to get it, then stop.
2. Ask for the solution name (PascalCase, for example `Shop` or `Acme.Booking`) and whether to keep the sample feature. The sample (slots and reservations) shows where each piece of code goes; recommend keeping it for a first project and deleting it later.
3. Install or update the template and create the solution:
   ```bash
   dotnet new install SoftwareFirst.Stoa.Templates
   dotnet new stoa -n <Name>            # add --sample false for an empty solution
   cd <Name>
   ```
4. Prove it works: `npx no-qa-team run complete`. Every suite should pass. If one fails, read `.noqa/logs/<suite>.log` and fix the cause; do not skip suites.
5. Tell the user how to run it (`dotnet run --project src/<Name>.AppHost`), the demo users (`ana`, `ben`, `sam`, password `stoa-demo`, Development only), and that `AGENTS.md` has the conventions. Offer `/stoa:add-feature` for the first real feature.
