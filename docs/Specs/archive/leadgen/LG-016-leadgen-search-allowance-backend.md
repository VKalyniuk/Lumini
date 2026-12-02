# LG-016 - LeadGen search allowance backend

- **Status:** Implemented
- **Code readiness:** Independently reviewed and planned 2026-11-04; implement declared predecessors first.
- **Tier:** 2
- **Services:** LeadGenSearch.Sdk, LeadGenSearch.Application, LeadGenSearch.Infrastructure, LeadGenSearch.Api
- **Depends on:** Implemented LG-005; LG-011 for capability composition in the consumer
- **Architecture docs:** docs/Architecture/03-SDK-and-Contracts.md, docs/Architecture/09-Persistence-and-CQRS.md, docs/Architecture/11-Authentication-and-Authorization.md

Tier 2: adds an authorized SDK/API query and reads quota persistence across layers.

## Problem

`Searches/RunSearch.cs` enforces `SearchOptions` through `ISearchQuota`, but
`Sdk/ISearchApi.cs` exposes only run/list/detail. A user discovers daily exhaustion
by submitting a command. `Infrastructure/Quota/EfSearchQuota.cs` reserves units;
using it to build a preview would consume allowance. Existing source counters are
global, so exposing their raw values would also reveal other organizations' activity.

Product basis: LG-DEC-04/07 and product document 05 sections 8-9. This change reports
the configured allowance; it does not assert that configuration matches current
provider pricing or that a snapshot grants permission to run.

## Outcome

1. **R1 - Scope.** An authenticated Search-Read caller can read an allowance snapshot
   for the active organization itself. Resolve it from `ICallerContext`, with the
   existing permission gate. No organization/source selector, descendant aggregation,
   service admission or anonymous access. Missing context is forbidden.
2. **R2 - Read only.** Read existing `organization_daily_usage` and
   `source_monthly_usage` rows without tracking or writing. An absent row means zero
   reserved units. Never call either `TryReserve*` method or `IBusinessSource`.
   Reservations, not completed Search rows, remain the authoritative usage count.
3. **R3 - Snapshot.** Capture `TimeProvider.GetUtcNow()` once. Return the active
   organization ID, capture time, UTC daily reset, effective nonnegative daily limit,
   reserved daily count and nonnegative remaining count. A lowered limit may be below
   the reserved count; retain the count and clamp only remaining to zero. A configured
   nonpositive limit is disabled, not unlimited.
4. **R4 - Source privacy.** Return only `Available`, `Exhausted` or `Disabled` for
   the configured source allowance, plus its next reset instant. Do not return global
   counts, remaining units, monthly limit, organization contributions or a billing
   balance. This coarse shared availability can change because of other organizations.
5. **R5 - Boundaries.** Compute the daily key/reset in UTC. Compute the source key
   with existing `SourceMonth.Of` and `SourceZone`; compute the next local month
   boundary in that zone and convert to an offset-bearing instant, including daylight
   saving changes. Never use the browser zone or a fixed Pacific offset.
6. **R6 - Advisory semantics.** Return configured MaxResults, MaxSourceRequests and
   Timeout as per-run bounds. No `CanRun` promise: Search Write, LG-011 capability
   gates and atomic admission still decide a submitted run. Two reads need not form
   a serializable cross-counter snapshot; concurrent reservations may make it stale.
   A failed read fails the whole query without a fabricated zero-usage response.
7. **R7 - Transport.** Use the normal `Result<T>` envelope and service authorization
   pipeline. Apply `Cache-Control: no-store` to success and error responses on this
   endpoint. Logs exclude tokens and query/website/provider content. Cancellation
   propagates to the read and never reserves or refunds units.

## Out of scope

Quota mutation/reset/refund, provider billing alerts, new pricing assumptions,
configuration editing, admin reporting, capability permission decisions and UI
(LG-017). Existing reservation SQL and run failure semantics remain authoritative.

## Contracts

All names below are **proposed additions**, not claims about existing code.

- Add `Searches/Queries/GetSearchAllowanceQuery : IQuery<SearchAllowanceDto>` with
  `[RequiresPermission(EntityType.Search, AccessType.Read)]`, no request fields and
  no service allow-list. Resolve active organization again in its handler.
- Add `ISearchApi.GetAllowanceAsync(CancellationToken)` and
  `SearchEndpoints.Allowance = "/allowance"`; map only GET
  `/api/searches/allowance` in `Api/Endpoints/Searches.cs`. Verify the literal route
  takes precedence over the existing `/{id}` endpoint; allowance is not an ID lookup.
- `SearchAllowanceDto`: `Guid OrganizationId`, `DateTimeOffset CapturedAt`,
  `int DailyLimit`, `int DailyReserved`, `int DailyRemaining`,
  `DateTimeOffset DailyResetsAt`, `SourceAllowanceState SourceState`,
  `DateTimeOffset SourceResetsAt`, `int MaxResults`, `int MaxSourceRequests`,
  `TimeSpan Timeout`. State enum: `Available`, `Exhausted`, `Disabled`.
- Add application port `ISearchAllowanceReader.ReadAsync(Guid organizationId,
  DateOnly day, string source, DateOnly month, CancellationToken)` returning
  internal daily/source reservation counts. Implement in Infrastructure/Quota with
  parameterized reads from the existing tables, using the primary database. Register
  beside `ISearchQuota` in `ConfigureInfrastructure.cs`; do not expose a public
  arbitrary-key counter endpoint. Keep query handler response exactly the query type.

Use `IBusinessSource.GooglePlaces` as the source key, matching `RunSearch`; do not
infer a provider key from configuration. The reader uses the scoped write context's
primary connection, with balanced `OpenConnectionAsync`/`CloseConnectionAsync` in
`try/finally`, as `EfSearchQuota` does. Execute two sequential parameterized SELECTs;
dispose commands, propagate cancellation and never start a transaction or call
SaveChanges. Do not run concurrent commands over that scoped context.

Set no-store in service middleware for the exact allowance path before authentication
and endpoint execution, so binding, authorization and exception responses retain it.
An endpoint filter alone does not establish this guarantee. The disposable host check
must exercise those failures through the real middleware order.

## Domain

No aggregate, event, table, migration or retention change. Existing usage rows survive
organization deletion as LG-005 specifies. No new tracking of provider content.

## Acceptance

`Kmg.Lumini.LeadGenSearch.Application.UnitTests`:

- `GetAllowance_NoActiveOrganization_RefusesBeforeReadingCounters` (R1)
- `GetAllowance_ActiveOrganization_ReadsOnlyItsDailyUsage` (R1-R2)
- `GetAllowance_MissingRows_ReturnsZeroDailyUsageAndAvailableSource` (R2-R4)
- `GetAllowance_LoweredOrDisabledLimits_ClampsRemainingWithoutLosingReservedCount` (R3-R4)
- `GetAllowance_SharedSourceUsage_ReturnsOnlyCoarseAvailability` (R4)
- `GetAllowance_UtcDayBoundary_UsesOneCapturedInstant` (R3, R5)
- `GetAllowance_PacificMonthAcrossDst_ReturnsCorrectNextResetInstant` (R5)
- `GetAllowance_ConcurrentReservation_DoesNotPromiseAdmissionOrMutateCounters` (R2, R6)
- `GetAllowance_ReaderFailsOrCancels_DoesNotFabricateAllowance` (R6-R7)

`Kmg.Lumini.LeadGenSearch.Infrastructure.UnitTests`:

- `ReadAllowance_SuppliedKeys_UsesParameterizedReadOnlyCommands` (R1-R2)
- `ReadAllowance_MissingRowsOrCancellation_ReturnsZeroOrPropagatesCancellation` (R2, R7)

Endpoint/permission verification in a disposable host: Search Read/Write succeeds;
Lead-only, anonymous and wrong-application callers fail; wrong methods do not mutate;
no-store covers envelopes and failures. Inspect sanitized logs. Fake commands test
SQL intent; a disposable PostgreSQL check separately proves real table compatibility.

## Architecture docs at merge

- `09-Persistence-and-CQRS.md`: read-only allowance snapshot and period semantics.
- `03-SDK-and-Contracts.md`: the new query/DTO and coarse source state.
- `08-Testing-Strategy.md`: Infrastructure command-test exception, if needed.

## Plan

Implement the additive SDK/query first, the primary counter reader next, then the
HTTP surface. Reuse SearchOptions, SourceMonth, SourceZone and the real permission
pipeline; no quota writer, provider call, table or migration is added. The backend
can land before LG-011; its consumer composes capability gates separately.

Each task builds its changed projects and runs its assigned unit cases plus RepoLint.
Deploy the additive API before LG-017 exposes it. Final implementation verification
uses a disposable host/database for real routing, no-store, permission and SQL checks;
it must run before close-out, independently of LG-020's later comprehensive harness.
Do not introduce DB/HTTP I/O into existing UnitTests projects.

### Pre-code review (2026-11-04)

Independent spec-reviewer: ready for planning, no verified findings. Main-agent
corrections made primary-connection ownership and pre-authentication no-store explicit.
Product-owner confirmed the information boundary (LG-DEC-21). Tech-lead confirmed
the amended reader/no-store design; no further findings. No production
code or database verification has been performed by preparing this plan.

Final independent plan-audit: ready; every named Acceptance case has one task owner.

## Tasks

Wave 1: 1 - Wave 2: 2 - Wave 3: 3

- [x] 1. **Publish the allowance contract and implement snapshot decisions.**
  Add SDK query/DTO/enum, ISearchApi method and route constant. Add ISearchAllowanceReader port and the Application handler over injected options, clock and source zone. Handler resolves active context, captures once and computes counts/states/resets without I/O beyond the port. Published SDK addition; no migration.
  Tests/cases shipped:
  - `GetAllowance_NoActiveOrganization_RefusesBeforeReadingCounters`
  - `GetAllowance_ActiveOrganization_ReadsOnlyItsDailyUsage`
  - `GetAllowance_MissingRows_ReturnsZeroDailyUsageAndAvailableSource`
  - `GetAllowance_LoweredOrDisabledLimits_ClampsRemainingWithoutLosingReservedCount`
  - `GetAllowance_SharedSourceUsage_ReturnsOnlyCoarseAvailability`
  - `GetAllowance_UtcDayBoundary_UsesOneCapturedInstant`
  - `GetAllowance_PacificMonthAcrossDst_ReturnsCorrectNextResetInstant`
  - `GetAllowance_ConcurrentReservation_DoesNotPromiseAdmissionOrMutateCounters`
  - `GetAllowance_ReaderFailsOrCancels_DoesNotFabricateAllowance`
  Depends on: none

- [x] 2. **Read allowance counters on the scoped primary connection.**
  Add the Infrastructure/Quota reader, balanced connection handling and DI registration beside ISearchQuota. Keep SELECTs sequential and parameterized; use command fakes for pure unit assertions. Document/run the disposable PostgreSQL compatibility probe at implementation review; do not depend on LG-020.
  Tests/cases shipped:
  - `ReadAllowance_SuppliedKeys_UsesParameterizedReadOnlyCommands`
  - `ReadAllowance_MissingRowsOrCancellation_ReturnsZeroOrPropagatesCancellation`
  Depends on: 1

- [x] 3. **Expose the mediated GET with complete no-store coverage.**
  Map the literal allowance route and exact-path service middleware before authentication. Run the Acceptance host/permission matrix and sanitized-log check, including failures and wrong methods; SQL checks belong to task 2's review evidence. Update the listed architecture sections and index at close-out. API deploys before LG-017; no migration.
  Depends on: 1, 2

## Review

Round 1, security-reviewer (range origin/main..HEAD): PASS, no findings. Not reviewed: code,
ui, ux (review=none, owner's default). Not run, to be done at deployment: the disposable-host
permission matrix and sanitized-log check, the real `/allowance` versus `/{id}` routing
check, and the disposable PostgreSQL probe of the two SELECTs; static review only. The
LeadGen BFF route for allowance (and its no-store forwarding) belongs to LG-017.

## Open questions

- Information boundary? Confirmed default by product-owner, 2026-11-04, LG-DEC-21:
  active-organization reservations and coarse source availability only.
- Reader ownership? Confirmed by tech-lead, 2026-11-04: sequential primary SELECTs,
  balanced scoped-context connection ownership, no cross-counter transaction/cache.
- Source capacity still uses deployed configuration; checking current source-use and
  billing evidence remains LG-011's deployment gate, not a pricing claim in this draft.
