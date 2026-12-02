# LG-040 - Synthetic Search resource budget checks

- **Status:** Implemented
- **Code readiness:** Independent spec/technical review and plan audit passed 2026-11-04; implement declared predecessors first.
- **Tier:** 2
- **Services:** LeadGen.Bff, LeadGenSearch, Access (test-only verification)
- **Depends on:** LG-020, LG-036, LG-038, LG-039, LG-021, LG-022, LG-023, LG-024, LG-025
- **Architecture docs:** docs/Architecture/08-Testing-Strategy.md

Tier 2: composed service/persistence verification; no production behavior is changed.

## Problem

`RunSearch` bounds results, source requests and deadline, while LG-021..025 propose adapter robustness. LG-020 checks their outcomes manually. A fast source-only unit test does not show the composed service enforces these bounds without replay when response/processing delays or duplicate pages occur.

## Outcome

1. **R1.** Add budgets suite with a fresh LG-020 fixture per phase (amended, see *Phases*), one authenticated writer and deterministic external source replacement. Cases: sixty unique results in three pages, duplicate-only pages with fresh tokens up to cap, early source failure after one page, source delay beyond a short test deadline, and disconnected caller. Preserve the owning specs' terminal status/reason and cancellation persistence rules; never require a persisted canceled request.

2. **R2.** Use LG-038's required per-call-GUID observer to record dispatched source calls. Correlate returned unique reference counts from each response, or persisted references after settlement if disconnected. Every synthetic query prefix carries a unique opaque call GUID mapped privately to its request; no production DTO/header change. Assert each request's ceilings independently, including all four concurrent requests, and no second run/replay after disconnect. Require cancellation acknowledgement and settled flag before inspection; uncertain completion or missing correlation fails, never proves rollback.

3. **R3.** Use configurable one-second service Search timeout in the delayed-source case and five-second runner observation bound after readiness, both reversible test defaults. Assert eventual termination/no new source call after settlement, not a strict production latency SLA. Report elapsed duration with configuration and tested commit; the two-minute product hard-stop remains unchanged. No performance threshold derived from synthetic work is advertised as real Google latency.

4. **R4.** Run a bounded workload of ten sequential searches and a separate four-request concurrent workload with quota high enough for exactly those cases. Assert each run's bounds and stable completion, collect elapsed times and process peak working set as diagnostic measurements. Do not gate on unmeasured memory/percentile baselines or claim load capacity; these diagnostics exclude startup/warm-up and include fixture identity.

5. **R5.** Expose -CheckSuite budgets using LG-036 reports/lifecycle. Missing prerequisites, count mismatch, observation timeout or cleanup failure exits nonzero. No real source calls, paid traffic, new production metrics service or changes to deployment/pipeline gates. Provider HTTP parser byte-budget behavior remains LG-021/022's adapter tests and is not proved by a replaced source port.

## Out of scope

New product scope, source permissions, pilot country/launch authorization, production
configuration, live deployment evidence and repairs to production behavior. File any
behavior defect against its owning spec; do not weaken an assertion to pass it.

## Contracts

Proposed implementation files: LG-036 Pilot.Checks `SearchBudgetChecks.cs`, isolated scripted source scenarios and README.md.

Use existing System.Diagnostics measurement APIs and a finite observer protocol shared with LG-038 by reference, not a new public telemetry contract. Workload ceiling is ten sequential plus four concurrent, no indefinite stress loop. Give every observation timeout a named setting and cap any user override at ten minutes per suite; reject nonpositive/unbounded settings. Raw process/environment output is never attached.

The proposed command is `pwsh -File test/LeadGen/pilot/start.ps1 -RunId <guid> -CheckSuite budgets`.
The script owns foreground lifetime and passes cancellation to checks, awaits disposal,
then emits a safe report. This is an explicit opt-in local regression command, not an
ordinary unit/IntegrationTests project discovered by pipelines/steps/dotnet-test.yml.
Do not add external-container requirements to existing fast PR gates. Register all
new files/projects in matching Lumini.slnx folders and regenerate the docs index.

### Phases (tech-lead, DECIDED 2026-11-09)

Amends R1's "fresh fixture per scenario": one fresh LG-020 fixture per phase, using LG-038's child-run phases and report merge (a case declared in several phases passes only if every declaring phase passes).

| Phase | Daily / monthly allowance | Search timeout | Cases |
| --- | --- | --- | --- |
| budgets-caps | 4 / 12 | 2 min | three pages; duplicates and early failure; the disconnect half of DeadlineAndDisconnect; provider evidence |
| budgets-deadline | 1 / 1 | 1 s | the deadline half of DeadlineAndDisconnect; provider evidence |
| budgets-workload | 14 / 42 | 2 min | ten sequential plus four concurrent; provider evidence |

Scenarios inside a phase stay independent under four conditions: (1) no quota limit decides a budgets-caps outcome - each search asserts its owning spec's exact terminal status and reason, so a quota refusal fails the case, and the monthly allowance (12) is above the phase's highest possible source requests (3 + 3 + 2 + 1 = 9); (2) quota usage is measured per scenario as a change, never a phase total; (3) source calls are counted by the scenario's own call GUID, persisted references read by call id; (4) the disconnected call settles, with cancellation acknowledged, before anything later in the phase is asserted - it runs last among the searches of budgets-caps, and a call that never settles fails the case and the phase.

## Domain

No migration or new invariant. Read-only database inspection is allowed only against
the isolated LG-020 fixture identified by the run ownership manifest and private
handoff. Refuse arbitrary database/service URLs or existing/persistent volumes.
Production SDK and HTTP contracts are unchanged. Future predecessor designs are
prerequisites, not claims that their test hosts/helpers already exist today.

## Acceptance

`Kmg.Lumini.LeadGen.Pilot.Checks` (proposed executable scenario checks, real I/O):
- Budgets_ThreeSyntheticPages_RespectResultAndRequestCaps
- Budgets_DuplicatePagesAndFailure_KeepOwningSpecOutcomes
- Budgets_DeadlineAndDisconnect_StopWithoutReplay
- Budgets_BoundedSequentialAndConcurrentRuns_CompleteWithinHarnessLimits
- Budgets_RealProviderEvidence_IsNotClaimed

Every scenario includes the R5 safe outcome/cleanup contract where applicable;
setup and cleanup failures are failures of every suite invocation, not separate
verification tasks. No scenario is claimed executed by accepting this design.

## Architecture docs at merge

- docs/Architecture/08-Testing-Strategy.md: opt-in fixture suite, coverage and remaining deployment limitations.
- docs/Architecture/07-CICD-Pipelines.md: record that these opt-in container checks are outside fast project discovery.

## Plan

Implement predecessors first. Keep the suite and its fixture integration together:
shared runner/AppHost/start.ps1 files cannot be edited by multiple tasks in parallel.
No migration, SDK change or deployment order beyond the declared predecessors.

## Tasks

Wave 1: 1. One coherent commit; expected under 12 files/1500 lines.

- [x] 1. Implement synthetic search resource budget checks in the files named under Contracts, register files/projects and update the stated architecture documentation. Ship all Acceptance checks: `Budgets_ThreeSyntheticPages_RespectResultAndRequestCaps`, `Budgets_DuplicatePagesAndFailure_KeepOwningSpecOutcomes`, `Budgets_DeadlineAndDisconnect_StopWithoutReplay`, `Budgets_BoundedSequentialAndConcurrentRuns_CompleteWithinHarnessLimits`, `Budgets_RealProviderEvidence_IsNotClaimed`. Run pure runner unit tests and the explicit fixture suite; a missing local runtime is recorded as an execution blocker, never Pass. Depends on: none

## Review

Not reviewed: review=none (owner's default). The range changes nothing under src/, so no reviewer was selected.

Implementation notes: three phases instead of a fixture per scenario, decided by tech-lead with four isolation conditions (*Phases*); the integrator verified the conditions in `SearchBudgetChecks.cs` and raised budgets-caps' monthly allowance from 9 to 12 in the task commit. The observer summary gained an optional `peakWorkingSetBytes` root field (schema stays 1) so the pilot host's peak working set is reported as a diagnostic. Timeouts are named defaults in `BudgetTimeouts` (request 30 s, observation 5 s, phase 3 min), validated as positive, ordered and within ten minutes per suite; no override is offered through start.ps1. `QuotaChecks.ReadUser`/`SignInAsync` became internal for reuse.

Residual: the budgets suite was not executed end to end during implementation (no container runtime or pwsh on the implementing machine); its first run is `pwsh -File test/LeadGen/pilot/start.ps1 -RunId <guid> -CheckSuite budgets`.

## Open questions

None unanswered. Test-only scope follows LG-020 and LG-DEC-09/13/16; no new product,
retention or source permission decision is introduced. Proposed fixture thresholds
are reversible engineering defaults, accepted by independent technical review.

### Pre-code review (2026-11-04)

Independent spec-reviewer/plan auditor: specs_021_025. Independent tech-lead/plan auditor: specs_026_030. Root verified findings against the cited production/predecessor files and incorporated these accepted corrections:

| Finding | Disposition |
| --- | --- |
| TL40: require per-call observer correlation for concurrent/disconnect cases; PA: serialize shared runner files through LG-037/038/039 predecessors. | Fixed in this design; both reviewers rechecked the revised text and task graph: READY-FOR-IMPLEMENT. |

Implementation (2026-11-09): the implementer grouped scenarios into three phases; tech-lead DECIDED the grouping with four isolation conditions (*Phases*).

All Acceptance names belong to exactly one task; no unanswered design question remains. Shared runner/start.ps1 files integrate sequentially in LG-036 -> LG-037 -> LG-038 -> LG-039 -> LG-040 order. This verdict is design readiness, not execution evidence.
