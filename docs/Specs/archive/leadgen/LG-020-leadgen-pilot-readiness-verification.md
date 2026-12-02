# LG-020 - LeadGen pilot readiness verification

- **Status:** Implemented
- **Code readiness:** Independently reviewed and planned 2026-11-04; implement declared predecessors first.
- **Tier:** 2
- **Services:** Access, Platform.Bff, LeadGen.Bff, LeadGen.Web, LeadGenSearch (test hosts/verification only)
- **Depends on:** LG-006..019 for complete slice acceptance; individual checks may run earlier
- **Architecture docs:** docs/Architecture/05-BFF-Topology.md, docs/Architecture/08-Testing-Strategy.md, docs/Architecture/09-Persistence-and-CQRS.md, docs/Architecture/11-Authentication-and-Authorization.md

Tier 2: specifies cross-service verification of authorization, persistence and deployed
boundaries. It does not authorize deployment or new production functionality.

## Problem

LG-006 records trusted TLS/effective ingress checks as unexecuted deployment gates.
LG-011/014 make real source use conditional. Existing unit projects can prove local
decisions but cannot prove deployed routing, PostgreSQL constraints, cross-service
caller identity, actual certificate trust or permitted egress. Product document 01
section 11 still has readiness items unchecked. Accepted designs alone do not close
those items, and browser mocks from LG-019 cannot close them either.

## Outcome

1. **R1 - Evidence matrix.** Add one pilot verification runbook with stable case IDs,
   requirement/spec references, prerequisites, exact setup/action/expected result,
   cleanup and an evidence field for each check below. Every run records tested
   commit, environment/configuration identity without secrets, time and operator.
   Outcomes are Pass, Fail, Not run or Not applicable with reason. Missing prerequisites
   never become Pass. A previous result is not silently carried to a new revision.
2. **R2 - Safe test setup.** Use disposable organizations/users with Search-only,
   Lead-only, combined Read and Write permissions, plus wrong-application/no-access
   users. Create through existing admin mechanisms, not a new bypass. State exact
   entity ownership and active organization before each check. Synthetic business
   data enters only through test-host replacements of `IBusinessSource` and
   LG-014's website-inspection port, never a production API/config flag. Preserve
   real authorization, proof, policy, admission, quota, persistence and messaging.
   Source-enabled deployment tests are a separate tier.
3. **R3 - Session and scope.** Through the actual BFF/service path verify sign-in,
   password-change gating, sign-out, expiry, organization switching across tabs,
   Search/Lead-only readiness and forbidden direct URLs. Prove list pages contain
   active-organization entities only, including readable descendants being excluded.
   Reuse session recovery semantics without write replay. Wrong methods/subpaths
   fail at exact proxy/API fallback and never return a successful SPA document.
4. **R4 - Search.** With deterministic source responses verify empty input rejection,
   zero-result completion, duplicate place deduplication, partial/failure reasons,
   per-run caps/deadline, history references without retained provider content and
   explicit fresh rerun. Dropping a response must not trigger an automatic second
   run. If persistence never occurred after cancellation, report that exact outcome;
   do not invent a durable queued job or retroactively claim all attempts have history.
5. **R5 - Leads and concurrency.** Verify single/bulk saves, preserved triage on an
   existing Lead, independent per-item outcomes, note/status editing, confirmed
   permanent removal and re-save after removal. Issue concurrent duplicate saves
   against real PostgreSQL: one active Lead per organization/business remains, with
   only the owning spec's successful/409 outcomes. Denied or foreign source proof
   cannot create a Lead. Losing a response never proves rollback.
6. **R6 - Quotas and retention.** Against an isolated database with small test limits,
   verify concurrent daily/source reservations cannot exceed configured ceilings,
   failed attempts retain reservations, preview GET does not reserve and period keys
   follow UTC day/SourceZone month. Inspect stored rows for reference-only retention;
   organization deletion removes owned Searches/results/Leads as the implemented
   consumer specifies, while content-free usage rows remain. Observe asynchronous
   cleanup within an explicitly recorded local timeout; a timeout is a failure.
7. **R7 - Conditional features.** Verify all disabled capability states remain usable
   for reference work. Test enabled attribution/filter/detail/discovery behavior
   with synthetic permitted-source fixtures, including missing website, Not checked,
   homepage failure and unverified candidates. A candidate is not an official-profile
   assertion; saving never depends on discovery success. Real external checks require
   the owning capability's source/origin evidence and configuration first.
8. **R8 - Deployment checks.** On the intended pilot environment verify trusted TLS
   with no certificate bypass, BFF-only public APIs, caller-token audience, no cookie
   and no third-party browser script, source key absent from client assets/responses,
   no-store where specified and no sensitive response logging. Verify effective
   ingress/BFF/service deadlines under LG-006/007, and real DNS/TLS/egress denial for
   LG-014's blocked address/origin cases. Unit mocks do not count for these checks.
   Keep `noindex` until a separate launch decision changes it.
9. **R9 - Release verdict.** Link actual unit, browser, database and environment evidence
   separately. Core-path failures block the pilot. Disabled optional capabilities
   may be Not applicable only with their disabled configuration and verified fallback;
   a claimed enabled capability with missing evidence blocks that capability. Pilot
   country/test set remains an owner decision; do not choose it in a test fixture.
   Never mark product readiness checkboxes from a draft or a runbook template.
   The delivery reviewer accepts the verification artifacts; tech-lead assesses
   technical execution evidence. The human owner alone authorizes the actual pilot
   and selects its country/test set and intended environment.
10. **R10 - Cleanup and records.** Test data uses a unique run prefix. Delete only
    the run's explicitly recorded disposable resources through existing mechanisms,
    after ownership checks. Do not reset production counters or use broad database
    truncation. Keep reports free of credentials, raw provider bodies and personal
    contacts. Record cleanup failures as unresolved work, not a successful clean run.

## Out of scope

New product behavior, paid provider calls, billing/pricing policy changes, selecting a
pilot country, automatic outreach/export, deployment automation, granting source-use
permission, broad deletion and declaring a pilot successful without executing checks.
Any gap in production behavior is filed against its owning spec rather than fixed by
weakening this matrix or inserting a production test bypass.

## Contracts

No public SDK or production-route changes. Add proposed verification artifacts under
`test/LeadGen/pilot/`: `README.md`, `cases.json`, `report-template.json`,
`fixtures/README.md`, `start.ps1`, `cleanup.ps1`, and two test-only executable projects:
`Kmg.Lumini.LeadGen.Pilot.AppHost` and `Kmg.Lumini.LeadGenSearch.PilotHost`.
A local `Directory.Build.props` opts these tool executables out of inherited xUnit
test settings; do not change the defaults for other tests. Register files/projects
in matching `Lumini.slnx` folders. Run outputs/manifests are ignored by git.

Case schema: `id`, `spec`, `rules`, `tier` (`unit`, `browser`, `database`,
`deployment`), `prerequisites`, `setup`, `action`, `expected`, `cleanup`.
Report schema: `commit`, `environment`, `capturedAt`, `operator`, `cases` with
`id`, `outcome`, `evidence`, `reason`, plus `cleanupOutstanding`. No credentials.

Use actual merged routes/DTOs from LG-006..018 in instructions. The following is a
proposed fixture, decided with tech-lead on 2026-11-04, not existing AppHost behavior:

- PilotHost references the production LeadGenSearch.Api assembly and test-only
  Microsoft.AspNetCore.Mvc.Testing 10.0.9, matching Quant's integration precedent.
  Launch the actual entry assembly under WebApplicationFactory; do not copy its
  middleware or add a source replacement switch to production. Its top-level Program
  is internal: construct test-only `PilotFactory<TEntryPoint>` via MakeGenericType
  using `typeof(ConfigureApi).Assembly.EntryPoint.DeclaringType`, then expose lifecycle
  through a test-only nongeneric interface. Configure the production content root,
  fixture environment and resource-assigned loopback port explicitly. Call
  [UseKestrel](https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.mvc.testing.webapplicationfactory-1.usekestrel?view=aspnetcore-10.0)
  before factory initialization so the actual BFF proxy can connect to it.
- In ConfigureTestServices, remove all IBusinessSource registrations and add
  ScriptedBusinessSource. Use synthetic query prefixes for zero results, duplicate
  pages, partial/error, delayed cancellation and pagination; unknown scripts fail.
  Also replace LG-014's merged IWebsiteSocialDiscovery port with a typed scripted
  implementation for homepage failure and completed found/not-found observations.
  Missing website exercises the actual handler's pre-inspection branch. Preserve
  the real handler, Search/rank proof, source policy and admission. Synthetic fixture
  origins are allowlisted only inside this host. Prohibit outbound provider/website
  traffic; fixture success is not evidence of adapter/robots/parser/DNS/TLS behavior.
- The test AppHost follows the production resource names, issuer/audiences and
  service references: real Access, Platform BFF for authenticated administration,
  LeadGen BFF, and PilotHost as `leadgensearchapi`. Use fresh PostgreSQL, RabbitMQ
  and Valkey per run with no persistent volume, UseDevDb or external database.
  Generate disposable credentials and caller signing keys; expose only loopback URLs.
- start.ps1 validates a unique GUID RunId and output paths under its ignored run
  directory, publishes the real Platform/LeadGen BFFs there, then starts the test
  AppHost. Launch published BFF DLLs as executable resources with their publish
  directory as working directory, supplying real WASM assets and production middleware.
  Set DOTNET_ENVIRONMENT and ASPNETCORE_ENVIRONMENT to PilotVerification on every
  process, including the factory (which otherwise defaults to Development). Do not
  use launch profiles or user secrets. Sanitize inherited application configuration
  before child startup, including ConnectionStrings__*, Services__*, CallerToken__*,
  Places__* and PlatformAdministrator__*; supply only explicit fixture settings.
- Create users/roles/organizations through ordinary authenticated Platform routes,
  including its existing `/auth/users/{userId:guid}/password` mechanism. Never replace
  caller context/authorization or insert role SQL. Record exact fixture ownership.
- Startup writes an ignored manifest with run identity, resource IDs and labels,
  never credentials. On Ctrl+C await resource disposal, then run cleanup.ps1 with
  the same RunId. Resolve and check every cleanup path and match resource IDs/labels
  before deleting only owned leftovers. No prune, truncation or blanket container
  deletion; incomplete cleanup exits nonzero and remains in the report.

Proposed commands from the repository root, implemented by this spec:

```powershell
pwsh -File test/LeadGen/pilot/start.ps1 -RunId <unique-guid> -Scenario baseline
# After stopping the foreground fixture with Ctrl+C:
pwsh -File test/LeadGen/pilot/cleanup.ps1 -RunId <same-guid>
```

The wrapper restores/builds its test AppHost and publishes the two BFFs; missing SDK,
Node, container runtime, browser or prerequisite code is a setup failure. A baseline
tests disabled-source fallback; an explicit synthetic-enabled scenario exercises
attribution/transforms/discovery through scripted ports, never real external sources.

LG-019 covers DOM/focus checks; this runbook references its actual reports and does
not duplicate a second browser harness. The runbook is not itself an automated test.

## Domain

No domain/migration change. Persistence and messaging checks exercise the existing
schema and invariants. Test database lifecycle is isolated from deployment resources.

## Acceptance

Named verification cases in the runbook (not new pure unit tests):

- `Pilot_SetupAndRevision_AreExplicitAndReproducible` (R1-R2)
- `Pilot_SyntheticHost_PreservesRealPipelineWithoutExternalSourceCalls` (R2, R4, R7)
- `Pilot_ActualSessionAndScope_EnforcePermissionsAcrossServices` (R3)
- `Pilot_ExactProxyAndUnknownMethods_DoNotReturnSpaSuccess` (R3)
- `Pilot_SearchOutcomesAndRerun_PreserveReferencesWithoutReplay` (R4)
- `Pilot_LeadSaveTriageAndRemoval_RespectOwningContracts` (R5)
- `Pilot_ConcurrentDuplicateSaves_LeaveOneActiveLead` (R5)
- `Pilot_QuotaPreviewAndConcurrentReservations_PreserveAtomicLimits` (R6)
- `Pilot_RetentionAndOrganizationDeletion_RemoveOwnedDataOnly` (R6)
- `Pilot_ConditionalFeatures_RequireEvidenceOrVerifiedDisabledFallback` (R7, R9)
- `Pilot_RealEnvironment_EnforcesTlsRoutingDeadlinesAndEgress` (R8)
- `Pilot_MissingEvidenceOrOpenCountry_DoesNotClaimLaunchReadiness` (R9)
- `Pilot_Cleanup_DeletesOnlyRecordedDisposableResources` (R10)

Acceptance of the **verification artifacts** requires every case to have runnable
steps and a reviewer to dry-run the synthetic setup, core session/Search/Lead flow,
one concurrency case and cleanup. Acceptance of an actual **pilot** additionally
requires the full applicable matrix on its tested revision/environment. They are
separate claims. Tests with DB/HTTP/browser I/O are integration/manual checks and
must not be placed in the existing pure `*.UnitTests` projects.

## Architecture docs at merge

- `08-Testing-Strategy.md`: pilot evidence matrix, fixture boundaries and invocation.
- `05-BFF-Topology.md`: link to verified deployment evidence only when actually run.
- `09-Persistence-and-CQRS.md`: durable facts corrected only from executed checks.

## Plan

Implement only after declared predecessor contracts land. Deliver a test-only real
entry-assembly host, then its isolated orchestration/lifecycle, then the matrix and
runbook over those concrete commands. Keep production entry points and authorization
unchanged. Dependencies on current drafts describe designs, not available code.

SDK impact: none; migrations: none; no production deployment order change. New test
dependencies follow the repository's existing Aspire and MVC-testing versions, with
no new production package. Each tooling commit builds and runs its locally runnable
smoke checks and RepoLint. Named cases below assign delivery of runbook definitions,
not execution of an actual pilot/deployment; task 1 requires only a host build and
its standalone script guards, since orchestration arrives in task 2. Final
implementation review dry-runs fixture startup, served
assets, authenticated administration, core session/Search/Lead, one concurrency case
and cleanup; verification execution is a review gate, not a task checkbox.

An actual pilot remains separate: owner-selected country/environment and the full
applicable evidence matrix are required. No source permission, TLS/egress evidence
or product readiness checkbox is established by accepting this specification.

### Pre-code review (2026-11-04)

Independent spec-reviewer found no verified defect in the initial draft, but required
technical fixture resolution. Tech-lead raised TL-20-1: runbook-only artifacts cannot
execute the promised synthetic real-service checks. Accepted: specify PilotHost,
test AppHost, entry-assembly DI replacement, start/cleanup and ownership above.
Follow-up verification found inherited Platform user secrets and absent discovery
fixtures; tech-lead resolved both with non-Development/published BFF isolation and
the existing proposed website-inspection port. Product-owner confirmed verdict
ownership (LG-DEC-23). The combined fixture has not been built or run by this review.

Final independent spec/technical review: ready. Plan-audit correction accepted:
runbook case definitions all belong to task 3; task 1 does not depend on later
orchestration to build/pass its local guards. Final audit: ready, exact case ownership.

## Tasks

Wave 1: 1 - Wave 2: 2 - Wave 3: 3

- [x] 1. **Add the test-only production entry-assembly host and scripted source ports.**
  Add the local tool props and PilotHost project/factory with explicit content root,
  fixture environment and Kestrel lifecycle. Replace only the two external source
  ports after production registration; use merged SDK/models for deterministic
  scripts. Unknown scripts and attempted external source work fail explicitly.
  No new production hook, SDK contract or migration. Register project/files.
  Depends on: none

- [x] 2. **Compose isolated pilot resources and ownership-checked startup/cleanup.**
  Add the test AppHost, start.ps1, cleanup.ps1 and ignored run manifest/output policy.
  Publish the real BFFs, sanitize inherited config, provision ephemeral dependencies
  and wire real services/auth audiences. Include ordinary admin fixture setup and
  exact run-owned teardown. No production deployment automation or migration.
  Depends on: 1

- [x] 3. **Deliver the executable evidence matrix and verdict runbook.**
  Add README, cases.json, report-template.json and fixtures/README over tasks 1/2's
  actual commands, real routes/DTOs and concrete prerequisites/actions/cleanup.
  Keep unit/browser/database/deployment evidence and full/partial browser reports
  distinct. Document explicit synthetic-enabled fixtures and the limits of port
  replacement; link real deployment checks without fabricating executed results.
  Update the listed architecture sections and generated index at close-out.
  Runbook case definitions shipped (execution is separate evidence):
  - `Pilot_SetupAndRevision_AreExplicitAndReproducible`
  - `Pilot_SyntheticHost_PreservesRealPipelineWithoutExternalSourceCalls`
  - `Pilot_ActualSessionAndScope_EnforcePermissionsAcrossServices`
  - `Pilot_ExactProxyAndUnknownMethods_DoNotReturnSpaSuccess`
  - `Pilot_SearchOutcomesAndRerun_PreserveReferencesWithoutReplay`
  - `Pilot_LeadSaveTriageAndRemoval_RespectOwningContracts`
  - `Pilot_ConcurrentDuplicateSaves_LeaveOneActiveLead`
  - `Pilot_QuotaPreviewAndConcurrentReservations_PreserveAtomicLimits`
  - `Pilot_RetentionAndOrganizationDeletion_RemoveOwnedDataOnly`
  - `Pilot_ConditionalFeatures_RequireEvidenceOrVerifiedDisabledFallback`
  - `Pilot_RealEnvironment_EnforcesTlsRoutingDeadlinesAndEgress`
  - `Pilot_MissingEvidenceOrOpenCountry_DoesNotClaimLaunchReadiness`
  - `Pilot_Cleanup_DeletesOnlyRecordedDisposableResources`
  Depends on: 1, 2
  Mechanical: yes

## Review

Implementation review is filled by `/implement`; independent pre-code review and
accepted technical correction are recorded under Plan. No scenario above has run here.

Not reviewed: review=none (owner's default); the range changes nothing under `src/`, so no
security review was selected. Whole-solution build, tests (10376) and RepoLint passed on 2026-11-08.

## Open questions

- Test composition? Tech-lead default, 2026-11-04: the two test-only hosts, actual
  entry-assembly factory, scripted source ports and owned lifecycle in Contracts.
- Actual-pilot gate: the owner selects country/test set and intended environment;
  technical evidence must be collected there. These do not block spec acceptance or
  synthetic artifact dry-run - product-owner, 2026-11-04; country remains open in doc 01.
- Verdict ownership and conditional Not applicable? Confirmed default by product-owner,
  2026-11-04, LG-DEC-23; only explicitly disabled, fallback-tested optional features qualify.
