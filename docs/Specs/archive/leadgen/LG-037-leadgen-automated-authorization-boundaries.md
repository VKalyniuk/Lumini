# LG-037 - Automated composed authorization boundary checks

- **Status:** Implemented
- **Code readiness:** Independent spec/technical review and plan audit passed 2026-11-04; implement declared predecessors first.
- **Tier:** 2
- **Services:** LeadGen.Bff, LeadGenSearch, Access (test-only verification)
- **Depends on:** LG-020, LG-036
- **Architecture docs:** docs/Architecture/08-Testing-Strategy.md

Tier 2: composed service/persistence verification; no production behavior is changed.

## Problem

`LeadGen.Bff/Program.cs` composes `UseBffSession`, `MapAuthEndpoints`, YARP and `MapApiFallback`; `ConfigureAuth.UseBffSession` rejects sessions belonging to another application. Existing local auth/proxy tests and LG-020 R3's manual cases do not automate this cross-service boundary with real sessions and grants.

## Outcome

1. **R1.** Add authorization suite to LG-036's runner. Use real LG-020 administration to create parent P, active child A, A's grandchild G and sibling B under P, Search-only and Lead-only Read users, combined Write user and no-access user. Seed one distinguishable Search and Lead in each P/A/G/B through allowed Write routes; give the tested user reach through G while A is active. Assert the seed baselines exist before testing exclusions; never write roles, sessions or permissions directly into SQL and never replace caller context.

2. **R2.** For each existing Search/Lead list GET, assert A's records are returned and P/G/B records excluded, even where grants reach G. Detail GET of a known forbidden sibling entity returns HTTP 200 with failed SDK Result StatusCode=403 and no DTO. Inspect both HTTP status and SDK Result envelope; a 200 envelope with failure is not a successful read.

3. **R3.** Exercise missing bearer, malformed bearer and a genuine Platform session presented to LeadGen: /auth/session must not yield a LeadGen session. Search-only user cannot mutate Leads; Lead-only user cannot run Searches; no-access user cannot read either. Assert the exact owning route's failure status/envelope and no new row/source call, with baseline counters captured before the attempt.

4. **R4.** Call wrong methods and descendant paths under registered /api routes and assert non-success with no text/html SPA success. Exercise sign-out then use the old bearer; it must no longer authorize. Use unique users per case to avoid rate-limit coupling. Do not manufacture caller JWTs or sign keys outside normal fixture startup.

5. **R5.** Expose -CheckSuite authorization via the same runner entry point; use LG-036 safe report and lifecycle. An unavailable service, fixture seed failure, unexpected envelope or cleanup failure is a failed run, not a skipped security case. These loopback checks do not establish real ingress, TLS or internet exposure.

## Out of scope

New product scope, source permissions, pilot country/launch authorization, production
configuration, live deployment evidence and repairs to production behavior. File any
behavior defect against its owning spec; do not weaken an assertion to pass it.

## Contracts

Proposed implementation files: LG-036 Pilot.Checks `AuthorizationChecks.cs`, fixture helpers and README.md.

All route names, request DTOs and SDK Result checks use the merged LG-006..020 interfaces; no new SDK/public route. Reuse private environment handoff, reports and fixture lifecycle. The decided boundary matrix follows ResponseDecorator and AuthEndpoints.Session:

| Case | Method/path | HTTP | Body expectation |
| --- | --- | --- | --- |
| Authorized lists | GET /api/searches and /api/leads | 200 | Successful Result, only A records |
| Forbidden sibling details | GET /api/searches/{id} and /api/leads/{id} | 200 | Failed Result, StatusCode 403, no Data |
| Read-only or no matching grant | POST /api/searches, POST /api/leads, PUT/DELETE /api/leads/{id} with otherwise valid owned payload | 200 | Failed Result, StatusCode 403, no mutation |
| No-access lists | GET /api/searches and /api/leads | 200 | Failed Result, StatusCode 403, no Data |
| Missing/malformed/wrong-application/signed-out bearer | GET /auth/session | 200 | SignedIn false, MustChangePassword false |
| Missing/malformed/signed-out bearer | GET /api/searches | 200 | Failed Result, StatusCode 401, no Data |
| Wrong method or descendant | PATCH /api/searches; GET /api/searches/{id}/extra; PATCH /api/leads; GET /api/leads/{id}/extra | 404 | No successful HTML/SPA document |

Each mutation case uses a user lacking that operation's Write permission and valid source proof so permission refusal is the only expected cause. Test actual proxy/API composition, with no permission bypass.

The proposed command is `pwsh -File test/LeadGen/pilot/start.ps1 -RunId <guid> -CheckSuite authorization`.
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
- Authorization_ListRoutes_ExcludeOtherOrganizationsAndDescendants
- Authorization_ForeignDetail_DoesNotDiscloseEntity
- Authorization_MissingMalformedAndWrongApplicationBearer_AreDenied
- Authorization_ReadOnlyAndNoAccessMutations_HaveNoSideEffects
- Authorization_WrongMethodAndSubpath_DoNotReturnSpaSuccess
- Authorization_SignedOutBearer_CannotBeReused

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

- [x] 1. Implement automated composed authorization boundary checks in the files named under Contracts, register files/projects and update the stated architecture documentation. Ship all Acceptance checks: `Authorization_ListRoutes_ExcludeOtherOrganizationsAndDescendants`, `Authorization_ForeignDetail_DoesNotDiscloseEntity`, `Authorization_MissingMalformedAndWrongApplicationBearer_AreDenied`, `Authorization_ReadOnlyAndNoAccessMutations_HaveNoSideEffects`, `Authorization_WrongMethodAndSubpath_DoNotReturnSpaSuccess`, `Authorization_SignedOutBearer_CannotBeReused`. Run pure runner unit tests and the explicit fixture suite; a missing local runtime is recorded as an execution blocker, never Pass. Depends on: none

## Review

Not reviewed: review=none (owner's default). The range changes nothing under src/, so no reviewer was selected.

Implementation notes: the suite builds its own topology (P, A, A's child, grandchild G, sibling B, roles, one user per case) in `AuthorizationFixture.cs` through the Platform BFF administration routes; LG-036's `PilotFixture` is unchanged. Two positive controls beyond the matrix guard against refusals passing for the wrong reason: G is readable by id, and a client route outside /api serves the SPA. A 429 from the loopback sign-in limit is waited out (at most 3 attempts) and never counted as a refusal.

Residual: the authorization suite was not executed end to end during implementation (no container runtime or pwsh on the implementing machine); its first run is `pwsh -File test/LeadGen/pilot/start.ps1 -RunId <guid> -CheckSuite authorization`.

## Open questions

None unanswered. Test-only scope follows LG-020 and LG-DEC-09/13/16; no new product,
retention or source permission decision is introduced. Proposed fixture thresholds
are reversible engineering defaults, accepted by independent technical review.

### Pre-code review (2026-11-04)

Independent spec-reviewer/plan auditor: specs_021_025. Independent tech-lead/plan auditor: specs_026_030. Root verified findings against the cited production/predecessor files and incorporated these accepted corrections:

| Finding | Disposition |
| --- | --- |
| SR037: decided exact transport/SDK envelope matrix. TL37: seeded reachable grandchild so descendant exclusion is nonvacuous. | Fixed in this design; both reviewers rechecked the revised text and task graph: READY-FOR-IMPLEMENT. |

All Acceptance names belong to exactly one task; no unanswered design question remains. Shared runner/start.ps1 files integrate sequentially in LG-036 -> LG-037 -> LG-038 -> LG-039 -> LG-040 order. This verdict is design readiness, not execution evidence.
