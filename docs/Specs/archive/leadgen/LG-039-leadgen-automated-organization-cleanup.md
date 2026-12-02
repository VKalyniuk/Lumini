# LG-039 - Automated organization deletion cleanup checks

- **Status:** Implemented
- **Code readiness:** Independent spec/technical review and plan audit passed 2026-11-04; implement declared predecessors first.
- **Tier:** 2
- **Services:** LeadGen.Bff, LeadGenSearch, Access (test-only verification)
- **Depends on:** LG-020, LG-036, LG-038
- **Architecture docs:** docs/Architecture/08-Testing-Strategy.md

Tier 2: composed service/persistence verification; no production behavior is changed.

## Problem

`RemoveSearchesOfDeletedOrganization.Handle` stages Lead deletion before Search deletion, relying on real bus commit/inbox behavior. `LeadConfiguration` restricts the Search foreign key while `SearchConfiguration` cascades results. Unit tests cannot show this completes through RabbitMQ/PostgreSQL or preserves another organization's rows; LG-020 R6 leaves that execution manual.

## Outcome

1. **R1.** Add cleanup suite with two disposable organizations A/B, each containing a Search and Lead referencing the same source/place identity and distinct notes. Use ordinary authenticated routes for seed and organization deletion, preserving real Access publication, bus, inbox and repository commits.

2. **R2.** Delete A through Platform's supported organization operation, then poll read-only fixture database observations until A's leads/searches/search_results are absent within a configurable 30-second local timeout. Poll every 100 ms using cancellation-aware delay; timeout is a failed case with safe remaining-row counts. Do not call the consumer directly or insert an OrganizationDeleted message as a shortcut.

3. **R3.** Assert B's Search/results/Lead and shared BusinessIdentity remain, B stays readable through its authenticated BFF, and A's content-free daily usage rows remain as existing semantics prescribe. Record baselines and compare exact owned IDs privately; no broad empty-table assertion. Do not assert that deleted organization quota records are personal-content retention.

4. **R4.** Restart only the test-owned LeadGenSearch PilotHost after delivery and verify the completed cleanup and B remain intact; reconnect via ordinary service discovery and wait for readiness within a 30-second timeout. This is restart durability, not a claim of injected duplicate-message delivery or exactly-once transport. No production consumer behavior is changed by this suite.

5. **R5.** Expose -CheckSuite cleanup using LG-036 reports and lifecycle. Cleanup of the fixture itself remains required even after assertion failure; scoped ownership checks must protect B until its assertions finish. Failure to delete/dispose a recorded run resource must stay in cleanupOutstanding and yield nonzero.

## Out of scope

New product scope, source permissions, pilot country/launch authorization, production
configuration, live deployment evidence and repairs to production behavior. File any
behavior defect against its owning spec; do not weaken an assertion to pass it.

## Contracts

Proposed implementation files: LG-036 Pilot.Checks `OrganizationCleanupChecks.cs`, fixture administration/restart helper and README.md.

No SDK, schema, migration or production service change. Restart uses a proposed private file channel under the ignored run directory. Atomically rename control/{requestId}.request.tmp to .request.json: schemaVersion=1, runId, requestId (GUID), operation=restartPilotHost. The owning AppHost watches only its run directory, validates runId/operation, de-duplicates requestId and maps it internally to its recorded PilotHost executable. No caller-selected resource ID/path/process is accepted. Stop/start only that owned resource through the orchestrator lifecycle. Atomically write matching .reply.json with runId/requestId/outcome=Ready|Failed, without credentials/raw errors. Runner waits at most 30 seconds for Ready and actual service readiness; missing/foreign/failed replies fail. Only one restart is pending. Disposal cancels the watcher and run cleanup removes only owned control files. Evidence is safe counts/case results only.

The proposed command is `pwsh -File test/LeadGen/pilot/start.ps1 -RunId <guid> -CheckSuite cleanup`.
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
- Cleanup_OrganizationDeleted_RemovesOwnedLeadsBeforeSearches
- Cleanup_DeletedOrganization_RemovesSearchResults
- Cleanup_OtherOrganizationAndSharedIdentity_RemainIntact
- Cleanup_UsageCounters_RemainContentFreeAndPresent
- Cleanup_ServiceRestart_PreservesObservedOutcome
- Cleanup_DeliveryTimeout_FailsWithSafeCounts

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

- [x] 1. Implement automated organization deletion cleanup checks in the files named under Contracts, register files/projects and update the stated architecture documentation. Ship all Acceptance checks: `Cleanup_OrganizationDeleted_RemovesOwnedLeadsBeforeSearches`, `Cleanup_DeletedOrganization_RemovesSearchResults`, `Cleanup_OtherOrganizationAndSharedIdentity_RemainIntact`, `Cleanup_UsageCounters_RemainContentFreeAndPresent`, `Cleanup_ServiceRestart_PreservesObservedOutcome`, `Cleanup_DeliveryTimeout_FailsWithSafeCounts`. Run pure runner unit tests and the explicit fixture suite; a missing local runtime is recorded as an execution blocker, never Pass. Depends on: none

## Review

Not reviewed: review=none (owner's default). The range changes nothing under src/, so no reviewer was selected.

Implementation notes: `cleanup` is a single-phase suite on the LG-036 path. `Cleanup_DeliveryTimeout_FailsWithSafeCounts` exercises the timeout path as a negative control: the same 100 ms wait over b's rows, which nothing deletes, with a one-second timeout, expecting "not removed" with b's exact safe counts; no consumer is stopped or bypassed. The 30-second delivery timeout is a named constant, not an environment setting, because the AppHost strips inherited PilotChecks settings. The writer is a LeadGen member of the parent with a role reaching a and b, since Access refuses to delete an organization that still has members. The AppHost restarts the pilot host with the orchestrator's restart command and waits up to 30 seconds for health; the runner gives the Ready reply and BFF readiness one 30-second deadline. AuthorizationFixture's setup helpers became internal for reuse.

Residual: the cleanup suite was not executed end to end during implementation (no container runtime or pwsh on the implementing machine); its first run is `pwsh -File test/LeadGen/pilot/start.ps1 -RunId <guid> -CheckSuite cleanup`.

## Open questions

None unanswered. Test-only scope follows LG-020 and LG-DEC-09/13/16; no new product,
retention or source permission decision is introduced. Proposed fixture thresholds
are reversible engineering defaults, accepted by independent technical review.

### Pre-code review (2026-11-04)

Independent spec-reviewer/plan auditor: specs_021_025. Independent tech-lead/plan auditor: specs_026_030. Root verified findings against the cited production/predecessor files and incorporated these accepted corrections:

| Finding | Disposition |
| --- | --- |
| TL39: decided private restart IPC operation/schema, ownership, de-duplication, timeout and cleanup. | Fixed in this design; both reviewers rechecked the revised text and task graph: READY-FOR-IMPLEMENT. |

All Acceptance names belong to exactly one task; no unanswered design question remains. Shared runner/start.ps1 files integrate sequentially in LG-036 -> LG-037 -> LG-038 -> LG-039 -> LG-040 order. This verdict is design readiness, not execution evidence.
