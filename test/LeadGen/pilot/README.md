# LeadGen pilot verification

The evidence matrix and verdict runbook of spec LG-020: how to run LeadGen's real services in an
isolated fixture, which checks to make, and how to report them. It is **not an automated test**.
Nothing here has been executed as a full run: the build machine this was written on had no container
runtime and no `pwsh`, so no case in `cases.json` is, or may be presented as, passed. The cases are
definitions; a result exists only in a report written by an operator after running one.

| File | Holds |
|---|---|
| `cases.json` | the 13 case definitions: `id`, `spec`, `rules`, `tier`, `prerequisites`, `setup`, `action`, `expected`, `cleanup` |
| `report-template.json` | the shape of a report: `commit`, `environment`, `capturedAt`, `operator`, `cases` (`id`, `outcome`, `evidence`, `reason`), `cleanupOutstanding` |
| `fixtures/README.md` | the fixture's organizations, roles, users, scripted source and its limits |
| `start.ps1`, `cleanup.ps1` | start and ownership-checked teardown of one run |
| `Kmg.Lumini.LeadGen.Pilot.AppHost/` | the test AppHost: Access, both BFFs, the pilot host and fresh dependencies |
| `Kmg.Lumini.LeadGenSearch.PilotHost/` | LeadGenSearch's real entry assembly with the two source ports replaced |
| `Kmg.Lumini.LeadGen.Pilot.Checks/` | the opt-in check suites a run executes with `-CheckSuite` (spec LG-036) |
| `Kmg.Lumini.LeadGen.Pilot.Checks.UnitTests/` | the runner's pure suite selection and report decisions |

## Prerequisites

A missing one is a setup failure (`start.ps1` exits 1), recorded as Not run, never as Pass.

- Docker or Podman, running (Aspire's own runtime setting is honoured, Docker otherwise).
- .NET SDK of the repository, Node.js and npm (the BFFs publish with their Tailwind build), git.
- PowerShell 7 (`pwsh`).
- For browser evidence: Chrome and the `test/LeadGen/ui-check` prerequisites (its README).
- For deployment evidence: the intended pilot environment, chosen by the human owner.

## Fixture run

From the repository root, on the commit to be judged:

```powershell
pwsh -File test/LeadGen/pilot/start.ps1 -RunId <unique-guid> -Scenario baseline
pwsh -File test/LeadGen/pilot/start.ps1 -RunId <another-guid> -Scenario synthetic-enabled
# After stopping a foreground run with Ctrl+C (start.ps1 cleans up by itself; running it again is safe):
pwsh -File test/LeadGen/pilot/cleanup.ps1 -RunId <same-guid>
```

`-RunId` is a new GUID per run (a reused one exits 2). `baseline` has every source capability off:
no search can run, so it shows the disabled fallback only. `synthetic-enabled` switches search, local
transforms and social discovery on, served by scripted ports; it is the scenario for every search and
Lead check. start.ps1 publishes the real Platform and LeadGen BFFs, starts the AppHost with fresh
PostgreSQL, RabbitMQ and Valkey, and creates the fixture through the Platform's ordinary routes. It
prints the loopback URLs of both BFFs and the Aspire dashboard when the fixture is ready; do the checks
**while it runs in the foreground**, because stopping it cleans up and deletes `credentials.json`.

Output goes to the ignored `test/LeadGen/pilot/runs/<RunId>/`:

| File | Holds | After cleanup |
|---|---|---|
| `manifest.json` | run identity, commit, whether the tree was dirty, scenario, container names and labels, the sanitized settings; no credentials | kept |
| `fixture.json` | organization, role and user ids and ownership; no credentials | kept |
| `credentials.json` | the generated administrator and user passwords | deleted |
| `containers.json` | the container ids the AppHost recorded | kept |
| `cleanup.json` | what was removed and what is outstanding | written by cleanup |

The password policy is the production default and the fixture changes no production behaviour. Anything
the shell exported under `ConnectionStrings__`, `Services__`, `CallerToken__`, `Places__`,
`PlatformAdministrator__` and the other prefixes start.ps1 lists is removed before startup.

### Calling the services

Sign in at the LeadGen BFF: `POST /auth/sign-in {"email","password"}` returns `{"token","mustChangePassword"}`
and the session is the bearer token, no cookie. Send `Authorization: Bearer <token>` to `/api/...`.
The routes the BFF proxies (anything else under `/api` is the BFF's 404 fallback):

| Route | Method | Request |
|---|---|---|
| `/api/searches` | GET, POST | list (`skip`, `take`, `status`, `text`); run: `{"query","location","organizationId?"}` |
| `/api/searches/{id}` | GET | one Search with its result references |
| `/api/searches/capabilities` | GET | `canRunSearch`, `canTransformLiveResults`, `canDiscoverSocialProfiles` |
| `/api/searches/allowance` | GET | daily and source counters, caps and deadline; `no-store`; reserves nothing |
| `/api/searches/{id}/results/{rank}/social-discovery` | POST | `{"id","rank","websiteUrl"}`; `no-store` |
| `/api/leads` | GET, POST | list (`skip`, `take`, `status`); save: `{"sourceSearchId","rank","organizationId?"}` returns `Added` or `AlreadySaved` |
| `/api/leads/{id}` | GET, PUT, DELETE | read; `{"status","note"}`; permanent removal |
| `/auth/session`, `/auth/sign-out`, `/auth/change-password`, `/auth/active-organization` | | `{"currentPassword","newPassword"}`; `{"organizationId"}` |

Administration (users, roles, organizations) is on the Platform BFF's `/api/...` and `/auth/...` with the
administrator from `credentials.json`.

Inspect the database with `docker exec -it lumini-pilot-<RunId>-postgres psql -U postgres -d lumini`
(`\dn` lists the schemas; the LeadGenSearch tables are `searches`, `search_results`, `leads`,
`business_identities`, `organization_daily_usage`, `source_monthly_usage`).

## Check suites

An automated, opt-in regression over a fixture run (spec LG-036). It is not a unit or integration test
project: no pipeline discovers it, and it needs everything under *Prerequisites*.

```powershell
pwsh -File test/LeadGen/pilot/start.ps1 -RunId <unique-guid> -CheckSuite retention
```

start.ps1 publishes the check runner with the BFFs, the AppHost starts it once both BFFs are healthy,
with the BFF URLs and the private connection to the run's LeadGenSearch database in its process
environment only, and stops the whole run when it ends. An unknown suite exits 2 before anything starts.
After cleanup, start.ps1 writes `runs/<RunId>/report.json` (schema version 1): commit, environment,
suite, each case's outcome, evidence (named booleans and counts only) and `cleanupOutstanding`. Any case
that is not Pass, a setup failure (every case Not run) and outstanding cleanup make the report Fail and
the exit code 1. A report is regression evidence of its commit only, never a pilot authorization.

`retention` runs in `synthetic-enabled`. The runner draws a nonce, searches as the `combined-write` user
for `pilot-retention <nonce>`, and the scripted source answers with businesses whose name, phone and
website path carry sentinels derived from it (`fixtures/README.md`); the query, location and note
never contain a sentinel. Every sentinel, the user's password and session token are withheld from the
report.

| Case | Checks |
|---|---|
| `Retention_LiveResponseSentinels_ArePresent` | positive control: the live Search answer carries the name, phone and website sentinels, the synthetic social discovery answer the social one |
| `Retention_ComposedWrites_ContainOnlyReferencesAndUserTriage` | after saving the Lead and setting its status and note: every text, JSON, XML, array and binary column of every table in the `leadgensearch` schema, listed from the catalog, holds no sentinel; the Search, its result rows, the business identity and the Lead with its note exist |
| `Retention_ReopenedEntities_DoNotRestoreLiveContent` | the Search and Lead reopened through the BFF hold their ids, ranks, place ids, query, location, status and note, and no sentinel |
| `Retention_MissingFixtureOrCleanupFailure_ExitsNonzero` | the runner refuses a handover whose run directory is missing, and a report with a Not run or Fail case exits nonzero; outstanding cleanup fails the report in start.ps1 after the runner ends |

The suite inspects the database read-only, in one read-only transaction, and only the run's own: the
handover is refused unless the database host is on loopback and the manifest names this run and suite.
Messages on RabbitMQ are not inspected, only what the service stored.

### Authorization suite

`authorization` (spec LG-037) runs in `synthetic-enabled` and checks the LeadGen BFF's composed boundary -
session, auth routes, proxy and API fallback - against real sessions and grants:

```powershell
pwsh -File test/LeadGen/pilot/start.ps1 -RunId <unique-guid> -CheckSuite authorization
```

Before any case, the runner signs in as the run's administrator and builds its own topology through the
Platform BFF's ordinary administration routes, under the LeadGen Platform organization (`fixtures/README.md`,
*Authorization suite*): parent `p`, its children `a` and `b`, and `a`'s grandchild `g`. Each of `p`, `a`,
`g` and `b` gets one Search (`pilot-duplicates authz-<org>-<nonce>`) and one Lead from its own writer
through the LeadGen BFF, and the run's database must hold all four before anything is tested. Every
password and session token is withheld from the report. A refused setup step, a missing seed or an
unavailable service fails every case (Not run, report Fail), never skips one.

| Case | Checks |
|---|---|
| `Authorization_ListRoutes_ExcludeOtherOrganizationsAndDescendants` | `GET /api/searches` and `/api/leads` answer a successful Result with `a`'s Search and Lead and nothing of `p`, `g` or `b`, while the same reader of `a` reads `g`'s by id (the grandchild is reachable, so its exclusion is the list's rule) |
| `Authorization_ForeignDetail_DoesNotDiscloseEntity` | `b`'s Search and Lead by id: HTTP 200, a failed Result with StatusCode 403, no data and none of `b`'s ids; `a`'s own read successfully |
| `Authorization_MissingMalformedAndWrongApplicationBearer_AreDenied` | no bearer, a malformed one and a genuine Platform session: `/auth/session` answers SignedIn and MustChangePassword false; the first two get a failed 401 Result with no data from `GET /api/searches`; the same user's own LeadGen session is signed in (positive control) |
| `Authorization_ReadOnlyAndNoAccessMutations_HaveNoSideEffects` | the Search-only and Lead-only readers and the no-access user try `POST /api/searches`, `POST /api/leads` (a valid unsaved rank of `a`'s Search), `PUT` and `DELETE /api/leads/{id}` on `a`'s Lead, and the no-access user both lists: each a failed 403 Result with no data; the Search, result, identity and Lead rows, reserved searches, source requests and `a`'s Lead row are as captured before the first attempt |
| `Authorization_WrongMethodAndSubpath_DoNotReturnSpaSuccess` | signed in: `PATCH /api/searches`, `GET /api/searches/{id}/extra`, `PATCH /api/leads`, `GET /api/leads/{id}/extra` answer 404 and no HTML document, while a client route outside `/api` still gets the SPA |
| `Authorization_SignedOutBearer_CannotBeReused` | a session that reads, signs out, then gives SignedIn false and a failed 401 Result with no data |

Each case signs in its own users. All BFFs are reached from loopback, so one address's sign-in limit (20 a
minute) covers the run; a 429 at sign-in is waited out, never counted as a refusal. Database reads are
read-only and only the run's own. These loopback checks do not establish a real ingress, TLS or internet
exposure.

### Quota suite

`quota` (spec LG-038) runs in `synthetic-enabled` and checks the real PostgreSQL quota under the real
Search handler and BFF:

```powershell
pwsh -File test/LeadGen/pilot/start.ps1 -RunId <unique-guid> -CheckSuite quota
```

The suite has phases, each a complete fixture run of its own, in order: `quota-daily`,
`quota-monthly`, `quota-boundary-1`, `quota-boundary-2` and `quota-boundary-3`. start.ps1 publishes once into `runs/<RunId>/publish`, records one child RunId per phase
in `runs/<RunId>/manifest.json` (`phases: [{name, runId}]`) before anything of the child exists, then
runs each child in `runs/<child RunId>/` with a copy of `publish/`, a manifest of today's shape plus
`parentRunId` and `phase`, its own containers and its own cleanup. The first phase whose AppHost exits
nonzero (a failed case included) or whose cleanup is outstanding stops the sequence; later phases are
Not run. `cleanup.ps1 -RunId <RunId>` cleans every recorded child, then the parent's `publish/`;
`cleanup.ps1 -RunId <child RunId>` cleans one child. `retention` and `authorization` are single-phase and
run exactly as before.

start.ps1 passes the phase as `LuminiPilot__Phase`; the AppHost checks it against the suite and passes
it to the runner as `PilotChecks__Phase`, which runs that phase's cases only and writes `phase` into
`checks.json`, and to the pilot host as `PilotHost__Phase`, with `PilotHost__RunId` and
`PilotHost__ObserverFile` (`runs/<child RunId>/observer.json`). The pilot host alone maps the phase to
`Search__DailySearchesPerOrganization` and `Search__MonthlySourceRequests` - 3 and 900 for `quota-daily`,
50 and 3 for `quota-monthly`, 50 and 900 for each boundary phase - and, for a boundary phase, a fixed
instant, replacing inherited values, and refuses to start unless the service resolved exactly those. Its call observer counts the scripted source's calls per test call id
(`fixtures/README.md`, *Scripted source*); the runner accepts its summary only for this run and phase,
with every call id present once and every call settled, and fails the case otherwise.

The parent's `report.json` (schema version 1) lists the suite's cases in suite order: a case is Pass
only when every phase declaring it passed, Fail when it failed in any, Not run otherwise - so a case
that passed inside a phase that did not pass is Not run, never Pass, and the run fails. Each phase's
own report - its RunId, outcome, reason, cases with their evidence and cleanup - is under `phases`, and a
phase whose `checks.json` lists other cases than it declares fails. Each child also keeps its own
`report.json`.

| Case | Checks |
|---|---|
| `Quota_ConcurrentDailyAdmissions_NeverExceedThree` | eight sessions of `combined-write` (organization `a`) wait at one barrier, then each runs `pilot-quota <callId>`: exactly three successful completed Results, each observed with one source call and stored completed; the other five a failed 409 Result with no data and no source call; `a`'s daily usage 0 before and 3 after (one day), the source's requests and the Search rows grew by 3 |
| `Quota_FailedSourceAttempt_RemainsReserved` | `b-combined-write` (organization `b`) runs `pilot-quota-fail`, answered as a failed, source-unavailable Search, then a valid `pilot-quota`: `b`'s daily usage, the source's requests and the source calls all grew by 2, and both Searches are stored with their status |
| `Quota_AllowanceReads_DoNotReserve` | five `GET /api/searches/allowance` of `b`: each a successful Result with daily limit 3 and `b`'s stored usage; no counter, Search row or source call changed |
| `Quota_ConcurrentOrganizations_ShareMonthlyCeiling` | phase `quota-monthly`: four sessions of `combined-write` (`a`) and four of `b-combined-write` (`b`), alternating, wait at one barrier, then each runs `pilot-quota <callId>`: exactly three successful completed Results across both, each observed with one source call and stored completed; the other five a failed 409 Result with no data and no source call; the source's usage 0 before and one row of 3 requests after; the Search rows grew by 3 while `a`'s and `b`'s daily usage grew by 4 each |
| `Quota_FixedBoundaryInstants_UseCorrectDayAndMonthKeys` | phases `quota-boundary-1..3`, one fixed instant each (below): an authenticated `GET /api/searches/allowance` of `a` must succeed first, or the phase's setup and the case fail; then one `pilot-quota <callId>` of `a`: a successful completed Result, observed with one source call and stored completed; `a`'s daily usage 0 before and 1 after, the source's 0 and 1; exactly one daily row and one source month row, whose keys equal the phase's expected literals |

Sessions are signed in before the phase starts. Each request must settle within 30 seconds and the phase
within 120 seconds; a timeout fails the case. Counters are read read-only from the run's own database,
and the report holds counts and booleans only, never a query, call id or token.

#### Boundary phases and the fixed clock

| Phase | Fixed instant | Expected day | Expected month |
|---|---|---|---|
| `quota-boundary-1` | 2026-01-31T23:59:59Z | 2026-01-31 | 2026-01-01 |
| `quota-boundary-2` | 2026-02-01T00:00:00Z (Los Angeles 2026-01-31 16:00) | 2026-02-01 | 2026-01-01 |
| `quota-boundary-3` | 2026-02-01T08:00:00Z (Los Angeles 2026-02-01 00:00) | 2026-02-01 | 2026-02-01 |

In a boundary phase only, the pilot host replaces the service's `TimeProvider` with `FixedUtcClock`,
which fixes `GetUtcNow()` and nothing else, so timers and the Search deadline stay real; the bearer
scheme keeps `TimeProvider.System`, because the BFF mints its service tokens on the real clock. The
host refuses to start unless both hold. The runner holds the expected keys as literals, never computed
with `SourceMonth.Of`. Each boundary phase is a fresh fixture, so this proves the keys, not a counter
rolling over within one database. The fixed clock also reaches messaging timestamps, retention deletes
(a past instant deletes nothing), Lead stamps, social admission windows and deleted-organization cleanup
of that service; a boundary phase runs only the boundary case. Access, the BFFs and the runner keep real
clocks.

### Cleanup suite

`cleanup` (spec LG-039) runs in `synthetic-enabled`, as a single-phase suite, and checks that deleting an
organization in Platform removes its LeadGen content through the real Access publication, RabbitMQ, the
LeadGenSearch inbox and its repository commits:

```powershell
pwsh -File test/LeadGen/pilot/start.ps1 -RunId <unique-guid> -CheckSuite cleanup
```

Before any case, the runner signs in as the run's administrator and builds, under the LeadGen Platform
organization, parent `p` and its children `a` and `b`, a role in `p` writing Searches and Leads, and one
writer who is a LeadGen member of `p` - so `a` has no member or role and Access accepts its deletion. The
writer seeds, through the LeadGen BFF, one Search (`pilot-duplicates cleanup-<org>-<nonce>`) in each of
`a` and `b`, a Lead from its first result and a note of its own; both Leads must reference one business
identity. The baselines - each seed's rows by exact id, a digest of `b`'s rows, `a`'s daily usage - are
taken before the deletion. A refused setup step fails every case (Not run, report Fail).

| Case | Checks |
|---|---|
| `Cleanup_OrganizationDeleted_RemovesOwnedLeadsBeforeSearches` | `a` is this invocation's own (created by it, the name it gave, neither `b` nor `p`); `DELETE /api/organizations/{a}` through the Platform BFF succeeds; within 30 seconds, polled every 100 ms, `a`'s Lead and Search are gone. The Lead's foreign key restricts its Search, so the Search going proves the Lead went first |
| `Cleanup_DeletedOrganization_RemovesSearchResults` | `a`'s Search had result rows before; none is left once it is gone |
| `Cleanup_OtherOrganizationAndSharedIdentity_RemainIntact` | `b`'s Search, results and Lead are stored exactly as before, the shared business identity is stored, and `b`'s Search and Lead read successfully through the LeadGen BFF |
| `Cleanup_UsageCounters_RemainContentFreeAndPresent` | `a`'s daily usage rows are present with the same days and reserved searches, in a table without a text, JSON, XML, array or binary column; they are counters, not personal content |
| `Cleanup_ServiceRestart_PreservesObservedOutcome` | the AppHost restarts the pilot host through the private channel below and answers Ready, `b` reads through the BFF again - all within 30 seconds - and `a`'s rows are still gone, `b`, the identity and `a`'s usage unchanged |
| `Cleanup_DeliveryTimeout_FailsWithSafeCounts` | negative control of the timeout: the same wait over `b`'s rows, which nothing deletes, with a one-second timeout ends not removed, with exactly `b`'s counts, and leaves them stored; a deletion not observed in time fails its case the same way, with remaining-row counts only |

The restart channel is private to the run: the runner writes `control/<requestId>.request.tmp` and renames
it to `.request.json` - `schemaVersion` 1, `runId`, `requestId` and `operation` `restartPilotHost`, nothing
else. Only this run's AppHost watches that folder; it accepts the request only for its own run and the
file's own id, handles each id once and one at a time, restarts the pilot host it recorded through the
orchestrator's lifecycle, waits for it to be healthy and writes `<requestId>.reply.json` atomically with
`outcome` `Ready` or `Failed`. A missing, foreign or failed reply fails the case. `control` is a removable
path of the run's manifest, so cleanup.ps1 removes it. The restart shows durability of the completed
cleanup, not redelivery or exactly-once transport; no consumer is called and no message inserted.

### Budgets suite

`budgets` (spec LG-040) runs in `synthetic-enabled` and checks that the real Search handler behind the real
BFF enforces a search's result cap, source request cap and deadline, and stops a disconnected caller's search
without replaying it:

```powershell
pwsh -File test/LeadGen/pilot/start.ps1 -RunId <unique-guid> -CheckSuite budgets
```

It is multi-phase, like `quota`, with one fresh fixture per phase, in order. The pilot host pins
`Search__MaxResults` 60, `Search__MaxSourceRequests` 3 and `Search__Timeout` for every phase, and sets the
allowances to exactly the phase's demand, replacing inherited values; it refuses to start unless the service
resolved them:

| Phase | Timeout | Daily / monthly | Cases |
|---|---|---|---|
| `budgets-caps` | 2 minutes | 4 / 12 | pages, duplicates and failure, the disconnected caller, provider evidence |
| `budgets-deadline` | 1 second | 1 / 1 | the delayed source, provider evidence |
| `budgets-workload` | 2 minutes | 14 / 42 | ten sequential and four concurrent searches, provider evidence |

Every search is `<script> <callId>` as `combined-write` (`fixtures/README.md`, *Scripted source*), and is
correlated three ways: its own answer, the observer's count of source calls for its call id, and the Search
stored with that call id in its query (status, reason, source requests, result rows and distinct place ids).
The observer summary is accepted only for this run and phase with every call present and settled.

| Case | Checks |
|---|---|
| `Budgets_ThreeSyntheticPages_RespectResultAndRequestCaps` | `pilot-budget-pages` offers four pages of twenty, each naming a next page: completed, sixty unique results, three source calls; stored completed with three requests and sixty rows of sixty place ids |
| `Budgets_DuplicatePagesAndFailure_KeepOwningSpecOutcomes` | `pilot-budget-duplicates`: completed at the request cap with twenty unique results and three source calls; `pilot-budget-fail`: partial, source unavailable, twenty results, two source calls; both stored with that outcome |
| `Budgets_DeadlineAndDisconnect_StopWithoutReplay` | `budgets-caps`: once the observer shows `pilot-budget-delay` began, the runner drops the request; within the observation bound the call is settled with its cancellation acknowledged, one source call, none more after a further window; a stored Search is never required, one if any holds no result. `budgets-deadline`: the same script answers failed, timeout, no result; one source call, settled with cancellation acknowledged, none more after a further window; stored with that outcome and one request |
| `Budgets_BoundedSequentialAndConcurrentRuns_CompleteWithinHarnessLimits` | after a successful allowance read (warm-up, not measured): ten sequential `pilot-budget-pages`, then four concurrent ones on four sessions behind one barrier; each within the bounds of the first case, and 42 source calls in all |
| `Budgets_RealProviderEvidence_IsNotClaimed` | in every phase: the scenario is `synthetic-enabled`, every observed source call belongs to a call the phase issued, and the source requests reserved equal the source calls observed; the report declares no real provider traffic, provider parser budget, production latency or load capacity |

Timeouts are named defaults with no override: 30 seconds a request, a five-second observation bound and
three minutes a phase, so the three phases stay within ten minutes; a nonpositive or out-of-order value is
refused before any case. Elapsed times, the configured deadline and the pilot host's peak working set before
and after the workload are reported as diagnostics only; nothing is gated on them, they exclude startup and
warm-up, and they are not Google latency or load capacity. The two-minute product deadline is unchanged.
Provider HTTP parser byte budgets stay LG-021/022's adapter tests: a replaced source port does not prove
them. Counters are read read-only from the run's own database; the report holds counts and booleans only.

## Evidence tiers

Each case has one `tier`; the verdict links the four separately and never lets one stand in for another.

| Tier | Meaning | Where it comes from |
|---|---|---|
| `unit` | pure unit tests, build and RepoLint of the revision | `dotnet test`, RepoLint `tests --changed-from <base> --run` |
| `browser` | the real client in a browser | LG-019 `test/LeadGen/ui-check` plus manual browser steps here |
| `database` | the real services and PostgreSQL of the fixture, driven over HTTP, no browser | this runbook on a fixture run |
| `deployment` | the intended environment, and the verdict rules | this runbook on that environment and the filled report |

ui-check reports its own `scope`: a `full` run has every case; a `partial` run (any `--case`) never
satisfies browser acceptance. Link the report with its `scope` and base URL. ui-check answers every
`/auth` and `/api` call from mocks, so it proves DOM, focus and layout, not authorization or integration.

## Outcomes and the report

Outcomes are `Pass`, `Fail`, `Not run` and `Not applicable`. Everything but Pass carries a `reason`.
A missing prerequisite is `Not run`. `Not applicable` is allowed only for an optional capability whose
disabled configuration and fallback are themselves evidenced. A result belongs to the commit it was
produced on; on a new commit every case is `Not run` until repeated. Copy `report-template.json` out of
the repository, fill it, and keep it free of credentials, raw provider bodies and personal contacts.
Do not commit a filled report.

## Cases

| Case | Rules | Tier |
|---|---|---|
| `Pilot_SetupAndRevision_AreExplicitAndReproducible` | R1-R2 | unit |
| `Pilot_SyntheticHost_PreservesRealPipelineWithoutExternalSourceCalls` | R2, R4, R7 | database |
| `Pilot_ActualSessionAndScope_EnforcePermissionsAcrossServices` | R3 | browser |
| `Pilot_ExactProxyAndUnknownMethods_DoNotReturnSpaSuccess` | R3 | database |
| `Pilot_SearchOutcomesAndRerun_PreserveReferencesWithoutReplay` | R4 | database |
| `Pilot_LeadSaveTriageAndRemoval_RespectOwningContracts` | R5 | database |
| `Pilot_ConcurrentDuplicateSaves_LeaveOneActiveLead` | R5 | database |
| `Pilot_QuotaPreviewAndConcurrentReservations_PreserveAtomicLimits` | R6 | database |
| `Pilot_RetentionAndOrganizationDeletion_RemoveOwnedDataOnly` | R6 | database |
| `Pilot_ConditionalFeatures_RequireEvidenceOrVerifiedDisabledFallback` | R7, R9 | database |
| `Pilot_RealEnvironment_EnforcesTlsRoutingDeadlinesAndEgress` | R8 | deployment |
| `Pilot_MissingEvidenceOrOpenCountry_DoesNotClaimLaunchReadiness` | R1, R9 | deployment |
| `Pilot_Cleanup_DeletesOnlyRecordedDisposableResources` | R10 | database |

## Known limits of the fixture

- Scripted ports replace `IBusinessSource` and `IWebsiteSocialDiscovery` only. A fixture success shows the
  real pipeline around the ports (authorization, proof, policy, admission, quota, persistence, messaging),
  never the Places adapter, robots, parsing, DNS, TLS or egress. Real checks are the `deployment` case.
- No test hook sets small quota limits. The case that needs them says how to export `Search__*` before
  start.ps1; that is outside the manifest and unverified by an executed run, so record it in the report.
- The fixture composes no Customer, Notifications or Quant service and no mail catcher.
- The pilot country and test set are the human owner's decision; no case chooses them.

## Verdict

Core-path failures (session, scope, search, Leads, quotas, retention, cleanup, deployment checks) block
the pilot. A claimed enabled capability with missing evidence blocks that capability; a disabled one may be
`Not applicable` with its configuration and verified fallback. The delivery reviewer accepts these
artifacts, tech-lead assesses the execution evidence, and only the human owner authorizes the pilot and
selects its country, test set and environment. A runbook, a template or a draft never ticks a readiness
checkbox.

## Cleanup

start.ps1 runs cleanup.ps1 after the AppHost exits. It removes only the containers whose name, run label,
resource label and recorded id match the manifest, with their anonymous volumes, and the published BFFs and
`credentials.json` after resolving each inside the run directory. There is no prune and no truncation.
Anything it cannot remove is listed as OUTSTANDING in `cleanup.json`, the exit code is 1, and the item goes
in the report's `cleanupOutstanding`; rerun cleanup.ps1 with the same RunId until it is clean.
