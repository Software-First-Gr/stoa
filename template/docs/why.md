# Why it is built this way

Each rule in this solution is here because its absence cost someone a bad week. The reasons, short.

**The rules live in the aggregate.** When booking logic sits in a handler, the next handler that books (an admin screen, an import) copies half of it. In `Slot.Logic.cs` the rule exists once, and every way into the data goes through it.

**Validate twice, on purpose.** The validator rejects bad input with a field-by-field answer the client can show. The aggregate refuses broken state whoever calls it. They catch different mistakes.

**Expected failures are results, not exceptions.** "This slot is full" is an answer, not a crash. Results keep the happy path and the refusals in plain sight, and cost no stack trace.

**Not yours is "not found".** Answering "forbidden" for someone else's reservation tells a stranger the id exists. "Not found" tells them nothing.

**Closed by default.** The fallback policy requires a signed-in user for any endpoint that does not say otherwise. Forgetting an attribute makes an endpoint too strict, which someone notices the same day, instead of too open, which nobody notices until it is in the news.

**A stored seat count with a row version.** Two customers booking the last seat at the same moment both read "1 left". Because each booking updates the slot's row, PostgreSQL's row version (xmin) lets only one save win; the other gets "changed meanwhile, try again". The functional tests race two bookings to prove it.

**Ids made in code.** `Guid.CreateVersion7()` is known before the insert (so the handler can return it) and sorts by time (so indexes stay compact).

**Time is injected.** Code that reads the clock directly cannot be tested at "23:59 the day before". `TimeProvider` can; the banned-API analyzer keeps `DateTime.Now` out.

**Test the build you ship.** The runner builds once in Release and every suite runs `--no-build` against that build. Debug builds tend to collect shortcuts, and a test that passes against a shortcut proves nothing.

**Real PostgreSQL in tests.** An in-memory provider passes queries PostgreSQL rejects and misses the row-version race entirely. Testcontainers starts the real thing in a couple of seconds.

**Sign in through the front door.** Tests get their token from the real endpoint with the real password. Test-only login routes have a way of shipping.

**The access matrix.** Authorization bugs are rarely in the rule; they are in the endpoint that forgot to apply it. One table says who may call what, written from what the product owner said, and one test per persona checks every endpoint and lists every difference at once. A new endpoint without an entry fails the build: *ask who should call it.* More in [no-qa-team](https://github.com/Software-First-Gr/no-qa-team/blob/main/docs/access-matrix.md).

**Architecture tests.** Layering rules written in a wiki get broken in the first busy sprint. Written as tests, they get broken in a pull request that goes red.

**Switchboard, not MediatR.** Same API, no licence surprises (Apache 2.0), under 700 lines, and it checks at startup that every request has exactly one handler and that no behavior silently skips a request type.

**One version per package, for the whole solution.** `Directory.Packages.props` means no project drifts onto its own version of EF Core.
