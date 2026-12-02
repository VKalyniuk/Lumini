# LG-036 - Automated reference-only retention checks

- **Status:** Implemented
- **Code readiness:** Independent spec/technical review and plan audit passed 2026-11-04; implement declared predecessors first.
- **Tier:** 2
- **Services:** LeadGen.Bff, LeadGenSearch, Access (test-only verification)
- **Depends on:** LG-020
- **Architecture docs:** docs/Architecture/08-Testing-Strategy.md

Tier 2: composed service/persistence verification; no production behavior is changed.

## Problem

`SearchConfiguration` and `LeadConfiguration` map reference-only records; `RunSearch` returns `FoundBusinessDto` only in its live answer. LG-020 R6 prescribes a database inspection but explicitly supplies a runbook, not an automated regression. Existing mapping/unit tests cannot prove the composed write pipeline and messaging retain no provider content.

## Outcome

1. **R1.** Run the real LG-020 synthetic-enabled Pilot AppHost, including PostgreSQL, RabbitMQ, Access and both BFFs. Generate per-run sentinels in synthetic business name, phone, website and social candidates; keep search query/location and user-entered note deliberately distinct from them. Create a Search, save a Lead and update its note through authenticated routes. Preserve real source policy, quota, authorization and commits.

2. **R2.** After successful responses, inspect only the disposable fixture database. Query all textual columns and JSON/text payloads in the leadgensearch schema (including inbox/outbox if present), with an identifier-quoted catalog-derived table/column list, looking for each sentinel. Fail if any sentinel occurs. Explicitly assert expected Search/result/BusinessIdentity/Lead reference rows and note exist, preventing an empty database from passing. Do not interpret allowed user notes/query/location as forbidden provider content.

3. **R3.** Reopen Search and Lead through the BFF and assert reference-only DTOs contain expected IDs/ranks/triage and no sentinel content; the original live Search answer must contain the business sentinels as a positive fixture control. Check the synthetic discovery result separately before navigation; absence of production source traffic is a fixture prerequisite.

4. **R4.** Add test-only executable Pilot.Checks and a retention suite. Extend the proposed LG-020 start.ps1 with -CheckSuite retention; no production fixture endpoint or configuration switch. Launch checks as an AppHost executable resource with explicit service URLs and private connection settings through process environment, never report/manifest/command arguments. Unknown suite and missing prerequisites exit nonzero; no silent skip. Start and dispose the fixture once per invocation.

5. **R5.** Write an ignored report using LG-020 commit/environment/case/outcome/evidence fields plus suite identifier and schema version 1. Evidence contains booleans/counts and safe case IDs only; no sentinels, tokens, connection strings, raw rows or HTTP bodies. Any assertion/setup/cleanup failure yields nonzero and records cleanupOutstanding. No report is a pilot authorization.

## Out of scope

New product scope, source permissions, pilot country/launch authorization, production
configuration, live deployment evidence and repairs to production behavior. File any
behavior defect against its owning spec; do not weaken an assertion to pass it.

## Contracts

Proposed implementation files: `test/LeadGen/pilot/Kmg.Lumini.LeadGen.Pilot.Checks/` (new executable), `test/LeadGen/pilot/Kmg.Lumini.LeadGen.Pilot.Checks.UnitTests/` (new), the LG-020 test AppHost, start.ps1 and README.md.

The new runner uses existing .NET HTTP/JSON APIs and the Npgsql dependency version already used by LeadGenSearch Infrastructure; add no new runtime dependency to production. LG-020's nearest pilot/Directory.Build.props opts executables out of test defaults. Give Pilot.Checks.UnitTests its own Directory.Build.props explicitly importing ../../../Directory.Build.props (test/Directory.Build.props from that project directory); do not import the pilot override there. The executable keeps the pilot tool defaults. Extract pure report/suite selection code for unit tests. DB assertions are executable scenarios, never mislabeled unit tests.

The proposed command is `pwsh -File test/LeadGen/pilot/start.ps1 -RunId <guid> -CheckSuite retention`.
The script owns foreground lifetime and passes cancellation to checks, awaits disposal,
then emits a safe report. This is an explicit opt-in local regression command, not an
ordinary unit/IntegrationTests project discovered by pipelines/steps/dotnet-test.yml.
Do not add external-container requirements to existing fast PR gates. Register all
new files/projects in matching Lumini.slnx folders and regenerate the docs index.

## Domain

No migration or new invariant. Read-only database inspection is allowed only against
the isolated LG-020 fixture identified by the run ownership manifest and private
handoff. Refuse arbitrary database/service URLs or existing/persistent volumes.
Production SDK and HTTP contracts are unchanged. Future predecessor designs are
prerequisites, not claims that their test hosts/helpers already exist today.

## Acceptance

`Kmg.Lumini.LeadGen.Pilot.Checks` (proposed executable scenario checks, real I/O):
- Retention_LiveResponseSentinels_ArePresent
- Retention_ComposedWrites_ContainOnlyReferencesAndUserTriage
- Retention_ReopenedEntities_DoNotRestoreLiveContent
- Retention_MissingFixtureOrCleanupFailure_ExitsNonzero

`Kmg.Lumini.LeadGen.Pilot.Checks.UnitTests` (proposed pure runner decisions):
- Report_SensitiveFixtureValues_AreOmitted
- Suite_UnknownName_RefusesExecution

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

Wave 1: 1. Wave 2: 2. Split bootstrap from the retention scenario to keep each task under about 12 implementation files/1500 lines; registration/index-only updates integrate with the owning task.

- [x] 1. Add the runner executable, pure report/suite-selection helper, UnitTests with explicit props import, and AppHost/start.ps1 owned lifecycle integration. Register files and ship `Report_SensitiveFixtureValues_AreOmitted`, `Suite_UnknownName_RefusesExecution`. Build and run pure tests; unknown suites refuse without starting resources. Depends on: none
- [x] 2. Add the retention scenario, catalog-based fixture inspection and reopen checks; register files and document the suite. Ship `Retention_LiveResponseSentinels_ArePresent`, `Retention_ComposedWrites_ContainOnlyReferencesAndUserTriage`, `Retention_ReopenedEntities_DoNotRestoreLiveContent`, `Retention_MissingFixtureOrCleanupFailure_ExitsNonzero`. Run explicit retention suite; a missing runtime is an execution blocker, never Pass. Depends on: 1

## Review

Not reviewed: review=none (owner's default). The range changes nothing under src/, so no reviewer was selected.

Residual: the retention suite was not executed end to end during implementation (no container runtime or pwsh on the implementing machine); its first run is `pwsh -File test/LeadGen/pilot/start.ps1 -RunId <guid> -CheckSuite retention`.

### Implementation notes

Deviations accepted by the integrator:

- `-Scenario` is optional with `-CheckSuite`, which fixes the scenario to `synthetic-enabled`.
- The report is written in two steps: the runner writes `checks.json`, and start.ps1 writes `report.json` from it, adding `cleanupOutstanding` after disposal.
- Sentinels are injected through a test-only `pilot-retention <nonce>` script in the LG-020 PilotHost scripted ports (`RetentionSentinels.cs` is compiled into both the PilotHost and Pilot.Checks); they are SHA-256-derived from the nonce, so the stored query never contains one.
- `Retention_MissingFixtureOrCleanupFailure_ExitsNonzero` checks the runner's refusal and nonzero exit at runtime; the cleanup-failure side is enforced by start.ps1 after disposal.

## Open questions

None unanswered. Test-only scope follows LG-020 and LG-DEC-09/13/16; no new product,
retention or source permission decision is introduced. Proposed fixture thresholds
are reversible engineering defaults, accepted by independent technical review.

### Pre-code review (2026-11-04)

Independent spec-reviewer/plan auditor: specs_021_025. Independent tech-lead/plan auditor: specs_026_030. Root verified findings against the cited production/predecessor files and incorporated these accepted corrections:

| Finding | Disposition |
| --- | --- |
| TL36: corrected nearest-props inheritance with explicit test props import; split bootstrap/retention for bounded task size. | Fixed in this design; both reviewers rechecked the revised text and task graph: READY-FOR-IMPLEMENT. |

All Acceptance names belong to exactly one task; no unanswered design question remains. Shared runner/start.ps1 files integrate sequentially in LG-036 -> LG-037 -> LG-038 -> LG-039 -> LG-040 order. This verdict is design readiness, not execution evidence.
