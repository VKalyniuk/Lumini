# LG-038 - Automated PostgreSQL quota race checks

- **Status:** Implemented
- **Code readiness:** Independent spec/technical review and plan audit passed 2026-11-04; implement declared predecessors first.
- **Tier:** 2
- **Services:** LeadGen.Bff, LeadGenSearch, Access (test-only verification)
- **Depends on:** LG-020, LG-036, LG-037
- **Architecture docs:** docs/Architecture/08-Testing-Strategy.md

Tier 2: composed service/persistence verification; no production behavior is changed.

## Problem

`EfSearchQuota.ReserveAsync` uses PostgreSQL INSERT ON CONFLICT with a conditional update outside the command transaction. `EfSearchQuotaTests` uses scripted ADO decisions; LG-020 R6 describes real concurrent reservations but leaves their execution manual. They cannot prove the real database ceiling under concurrent requests.

## Outcome

1. **R1.** Add quota suite in the isolated LG-020 fixture, with daily limit 3 and monthly source limit sufficiently above daily demand for the first phase. Use eight independently authenticated requests for one organization and a barrier before issuing valid one-page synthetic Searches concurrently. Assert exactly three successful responses, three source attempts, exactly three persisted successful Searches, and daily usage=3. All five unadmitted requests are HTTP 200 / failed Result StatusCode 409 with no Search Data; timeouts, source errors or commit failures fail the case.

2. **R2.** Run a separate fresh fixture phase with daily limit above demand and monthly source limit 3. Issue eight valid one-page searches across two organizations; assert exactly three successful responses and persisted successful Search rows, total source dispatches=3 and source_monthly_usage.requests=3 for the same source/month. The five monthly refusals are HTTP 200 / failed Result StatusCode 409 with no Search Data; their daily reservations remain without a persisted Search.

3. **R3.** Use a source failure script after successful reservation, then run a valid Search: prove failed source attempts consume the reservation and are not refunded. Execute LG-016 allowance GET repeatedly and prove it changes neither counter. Keep the real quota and handler; replace only the external source port as LG-020 permits.

4. **R4.** Period-key checks use separate fresh fixtures with explicit test TimeProvider registered at service startup and a single fixed instant per fixture. Exercise exactly three fixed instants, one fresh fixture each, on each side of a UTC-day and source-zone month boundary using actual SourceMonth.Of semantics (instants and expected keys under *Phases and fixed clock*). Compare observed keys with independently specified expected keys. This proves period-key correctness, not counter rollover/isolation within one persistent database. Never change clock mid-request or reset/truncate counters; reports omit real identifiers.

5. **R5.** Provide -CheckSuite quota, safe reports and owned cleanup via LG-036. Capture internal source invocation counts with a test-only in-process observer private to PilotHost, exposed to the runner by an AppHost-owned IPC/file channel inside the ignored run directory, never an HTTP production endpoint. Fail if observer data are missing; report counts only.

## Out of scope

New product scope, source permissions, pilot country/launch authorization, production
configuration, live deployment evidence and repairs to production behavior. File any
behavior defect against its owning spec; do not weaken an assertion to pass it.

## Contracts

Proposed implementation files: LG-036 Pilot.Checks `QuotaChecks.cs`, LG-020 PilotHost test observer/clock fixture and suite configuration.

The observer handoff is a run-owned JSON summary written atomically by the test host with runId/scenario/counters; accept only matching runId, complete scenario and settled requests. Each synthetic query prefix carries a unique test call GUID; record per-call source count, cancellation acknowledgement and settled flag. No production DTO/header change. Missing/duplicate call IDs fail; reports omit raw queries. A configurable test timeout defaults to 30 seconds for request settlement and 120 seconds per phase; timeout means failure. No sleeps replace completion barriers. SQL is read-only inspection of fixture tables.

The proposed command is `pwsh -File test/LeadGen/pilot/start.ps1 -RunId <guid> -CheckSuite quota`.
The script owns foreground lifetime and passes cancellation to checks, awaits disposal,
then emits a safe report. This is an explicit opt-in local regression command, not an
ordinary unit/IntegrationTests project discovered by pipelines/steps/dotnet-test.yml.
Do not add external-container requirements to existing fast PR gates. Register all
new files/projects in matching Lumini.slnx folders and regenerate the docs index.

### Phases and fixed clock (tech-lead, DECIDED 2026-11-08)

Decided during implementation, when the implementer found one run allows one fixture.

- **One phase = one child run.** A multi-phase suite runs one complete LG-020 run per phase, in sequence, each under its own child RunId created by start.ps1 and recorded in the parent manifest (`runs/<RunId>/manifest.json`, `phases: [{name, runId}]`) before the child's directory or containers exist. A child manifest adds `parentRunId` and `phase`; its containers, labels, fixture/credentials/checks/cleanup files and `cleanup.ps1 -RunId <child>` are today's shape. Build and publish happen once into the parent; each child gets a copy of `publish/`. The first phase whose AppHost exits nonzero or whose cleanup is outstanding stops the sequence; later phases are Not run. `cleanup.ps1 -RunId <parent>` cleans every recorded child. Single-phase suites (retention, authorization) keep today's path exactly.
- **Phase name travels by environment only:** start.ps1 sets `LuminiPilot__Phase`, `PilotRun` validates it against the suite; the AppHost passes `PilotHost__Phase`, `PilotHost__RunId`, `PilotHost__ObserverFile` (child run dir + `observer.json`) to the service and `PilotChecks__Phase` to the runner. `CheckSuite` gains `Phases` (name, cases); the runner runs only its phase's cases and writes `phase` into checks.json. The PilotHost alone maps a phase to `Search__DailySearchesPerOrganization`, `Search__MonthlySourceRequests` and an optional fixed instant, owning those keys like `PilotScenarioConfiguration.Apply`; `VerifyComposition` checks what was resolved.
- **Report merge** (start.ps1): cases in suite order; a case passes only if every phase declaring it passed, any Fail is Fail, else Not run; evidence kept per phase in an optional `phases` array; `schemaVersion` stays 1.
- **Quota phases:** `quota-daily` (daily 3, monthly 900, real clock: R1 on org a, then R3 on org b, measured as deltas); `quota-monthly` (daily 50, monthly 3, real clock: R2 across a and b); `quota-boundary-1..3` (50/900, fixed instant: R4 only, one valid search, then read `organization_daily_usage.day` and `source_monthly_usage.month`). Three instants are the minimum: two cannot tell a Los Angeles month from a UTC month. The runner holds the expected keys as literals, never computing them with SourceMonth.Of:

| Phase | Fixed instant | Expected day | Expected month |
| --- | --- | --- | --- |
| quota-boundary-1 | 2026-01-31T23:59:59Z | 2026-01-31 | 2026-01-01 |
| quota-boundary-2 | 2026-02-01T00:00:00Z (LA 2026-01-31 16:00) | 2026-02-01 | 2026-01-01 |
| quota-boundary-3 | 2026-02-01T08:00:00Z (LA 2026-02-01 00:00) | 2026-02-01 | 2026-02-01 |

- **Fixed clock:** `FixedUtcClock : TimeProvider` in the PilotHost overrides `GetUtcNow()` only (timers stay real, so the RunSearch deadline fires; no FakeTimeProvider). Boundary phases only, in `PilotFactory` `ConfigureTestServices`: replace `TimeProvider`, and `PostConfigureAll<JwtBearerOptions>(o => o.TimeProvider = TimeProvider.System)`. `VerifyComposition` checks both. Each boundary phase first makes an authenticated allowance GET; anything but success fails the phase setup and the case. Accepted reach in boundary phases: messaging timestamps and retention deletes (past instants delete nothing), Lead stamps, social admission windows and deleted-organization cleanup; boundary phases run only the boundary case. Access, the BFFs and the runner keep real clocks.
- **Observer:** generic `PilotCallObserver` (reused by LG-040) fed by `ScriptedBusinessSource`, call GUID and fail script carried in the synthetic query prefix; writes `observer.json` atomically (temp + move) as `{schemaVersion, runId, phase, calls:[{callId, sourceCalls, cancellationAcknowledged, settled}]}`.

## Domain

No migration or new invariant. Read-only database inspection is allowed only against
the isolated LG-020 fixture identified by the run ownership manifest and private
handoff. Refuse arbitrary database/service URLs or existing/persistent volumes.
Production SDK and HTTP contracts are unchanged. Future predecessor designs are
prerequisites, not claims that their test hosts/helpers already exist today.

## Acceptance

`Kmg.Lumini.LeadGen.Pilot.Checks` (proposed executable scenario checks, real I/O):
- Quota_ConcurrentDailyAdmissions_NeverExceedThree
- Quota_ConcurrentOrganizations_ShareMonthlyCeiling
- Quota_FailedSourceAttempt_RemainsReserved
- Quota_AllowanceReads_DoNotReserve
- Quota_FixedBoundaryInstants_UseCorrectDayAndMonthKeys

Every scenario includes the R5 safe outcome/cleanup contract where applicable;
setup and cleanup failures are failures of every suite invocation, not separate
verification tasks. No scenario is claimed executed by accepting this design.

## Architecture docs at merge

- docs/Architecture/08-Testing-Strategy.md: opt-in fixture suite, coverage and remaining deployment limitations.
- docs/Architecture/07-CICD-Pipelines.md: record that these opt-in container checks are outside fast project discovery.

## Plan

Implement predecessors first. Three sequential vertical slices (tech-lead, DECIDED
2026-11-08), each runnable end to end on what it has: the daily phase, then the phase
mechanism with the monthly phase, then the boundary phases. They share runner/AppHost/
start.ps1 files and are never parallel. Cases of a later task are absent from
CheckSuites until it lands.
No migration, SDK change or deployment order beyond the declared predecessors.

## Tasks

Waves 1, 2, 3: one task each, in order; about 15 files/1500 lines per task.

- [x] 1. Daily phase end to end, as a single-phase suite `quota` running phase `quota-daily` (see *Phases and fixed clock*): PilotHost phase limits and their check in VerifyComposition, the generic `PilotCallObserver` and `observer.json`, scripted one-page and failing source calls, AppHost variables, runner `QuotaChecks.cs`, read-only quota reads in FixtureDatabase, suite registration in CheckSuites/Program/PilotRun/start.ps1, unit tests for observer acceptance (runId mismatch, missing/duplicate call IDs, unsettled call) and suite selection. Ship `Quota_ConcurrentDailyAdmissions_NeverExceedThree`, `Quota_FailedSourceAttempt_RemainsReserved`, `Quota_AllowanceReads_DoNotReserve`. Run pure runner unit tests and the explicit fixture suite; a missing local runtime is recorded as an execution blocker, never Pass. Depends on: none
- [x] 2. Phase mechanism and the monthly phase: child runs, parent/child manifests, cleanup.ps1 of a parent, report merge, `LuminiPilot__Phase`/`PilotChecks__Phase`, `CheckSuite.Phases`, phase `quota-monthly`, phase/case selection unit tests. Ship `Quota_ConcurrentOrganizations_ShareMonthlyCeiling`. Single-phase suites keep today's path. Same execution rule as task 1. Depends on: 1
- [x] 3. Boundary phases: `FixedUtcClock`, the JwtBearer clock pin and startup check, the authenticated allowance gate, phases `quota-boundary-1..3` with the literal expected keys, Lumini.slnx and docs index, and the architecture docs at merge (08-Testing-Strategy: quota suite, phases and child runs, fixed-clock limits, "started and disposed once per phase; a single-phase suite once per invocation", with the matching PilotChecksMonitor comment; 07-CICD-Pipelines: opt-in, outside fast discovery). Ship `Quota_FixedBoundaryInstants_UseCorrectDayAndMonthKeys`. Same execution rule as task 1. Depends on: 2

## Review

Not reviewed: review=none (owner's default). The range changes nothing under src/, so no reviewer was selected.

Implementation notes: the first implementation attempt stopped before code; tech-lead decided the child-run phases, the fixed clock and the three-task split (*Phases and fixed clock*). Accepted deviations: in the merged report a case that passed inside a phase that did not pass is shown as Not run (never Pass), the overall outcome Fail, and the phase entry keeps its own case outcome; start.ps1 keeps its own copy of each phase's case ids, and a phase whose checks.json lists other cases fails; the allowance gate runs as the boundary case's first step, so its failure fails the case; the startup clock check also refuses a FixedUtcClock outside a boundary phase; the quota timeouts are fixed defaults (30 s per request, 120 s per phase) with no override.

Residual: the quota suite was not executed end to end during implementation (no container runtime or pwsh on the implementing machine); its first run is `pwsh -File test/LeadGen/pilot/start.ps1 -RunId <guid> -CheckSuite quota`. Whether JwtBearer reads `JwtBearerOptions.TimeProvider` in lifetime validation was not verified; the allowance gate settles it on that first run.

## Open questions

None unanswered. Test-only scope follows LG-020 and LG-DEC-09/13/16; no new product,
retention or source permission decision is introduced. Proposed fixture thresholds
are reversible engineering defaults, accepted by independent technical review.

### Pre-code review (2026-11-04)

Independent spec-reviewer/plan auditor: specs_021_025. Independent tech-lead/plan auditor: specs_026_030. Root verified findings against the cited production/predecessor files and incorporated these accepted corrections:

| Finding | Disposition |
| --- | --- |
| SR038: require exactly three successful responses and persisted rows in valid quota phases. TL38: narrowed fresh-fixture period claim to key correctness; added per-call observer correlation. | Fixed in this design; both reviewers rechecked the revised text and task graph: READY-FOR-IMPLEMENT. |

Implementation stop (2026-11-08): the implementer found one run gives one fixture, a fixed clock may reach token validation, and the task exceeds its size. tech-lead DECIDED the child-run phases, the GetUtcNow-only clock with a JwtBearer pin, and a three-task vertical split (*Phases and fixed clock*, *Tasks*).

All Acceptance names belong to exactly one task; no unanswered design question remains. Shared runner/start.ps1 files integrate sequentially in LG-036 -> LG-037 -> LG-038 -> LG-039 -> LG-040 order. This verdict is design readiness, not execution evidence.
