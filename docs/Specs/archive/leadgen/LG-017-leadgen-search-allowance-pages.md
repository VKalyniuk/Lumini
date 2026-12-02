# LG-017 - LeadGen search allowance presentation

- **Status:** Implemented
- **Code readiness:** Independently reviewed and planned 2026-11-04; implement declared predecessors first.
- **Tier:** 2
- **Services:** LeadGen.Web, LeadGen.Bff
- **Depends on:** LG-006, LG-007, LG-010, LG-011, LG-016
- **Architecture docs:** docs/Architecture/03-SDK-and-Contracts.md, docs/Architecture/05-BFF-Topology.md, docs/Architecture/11-Authentication-and-Authorization.md

Tier 2: integrates a new authorized backend operation through the BFF and client.

## Problem

`LeadGen.Bff/appsettings.json` currently allows Search list/run/detail only.
LG-007 proposes Search pages and LG-010 rerun prefill, but neither supplies a quota
snapshot before submission. LG-016 proposes that contract. Treating its daily
remaining count as a reservation would invite misleading promises and replay.
The current `LeadGen.Web/Pages/Home.razor` is still the authenticated placeholder;
the Search pages below are predecessor work, not files this draft claims exist.

Product basis: document 05 sections 8-9, LG-DEC-04/07/15 and LG-011 availability.

## Outcome

1. **R1 - Entry.** Show an English Search allowance section on the New search form,
   including LG-010 prefill. Preserve LG-007's Write-only `/searches/new` guard:
   Read-only navigation redirects to the list and fetches no form allowance. The
   backend requires Search Read; callers admitted to this form already hold Write.
   Compose with LG-011's capability result: positive allowance cannot override
   disabled source use or missing permissions. No allowance fetch on Lead-only pages.
2. **R2 - Fetch.** Read once on entry and on explicit Refresh allowance. After a run
   returns, refresh once while that same form/context remains mounted. No timer,
   polling, refresh-on-focus or retry loop. Duplicate refresh activation shares one
   in-flight read. Submission never waits for a successful allowance read.
3. **R3 - Meaning.** Display daily reserved/limit, remaining and reset time, capture
   time, per-run bounds and coarse source availability from LG-016. State: allowance
   is a snapshot and a run still needs server admission. Reserved includes failed or
   interrupted attempts; never label it completed searches. Show reset instants in
   UTC with an explicit UTC label; do not calculate quota periods in browser time.
4. **R4 - Exhaustion.** Daily zero or exhausted/disabled source allowance produces a
   textual warning and Refresh allowance. Exhausted usage shows its reset information;
   disabled configuration says disabled and never promises recovery at reset. Do not
   disable submission solely from this potentially stale snapshot; the current
   authorization/capability gates and server admission remain authoritative. No
   automatic submit at reset, countdown-triggered run or fabricated next-success time.
5. **R5 - Errors.** Distinguish loading, snapshot, refresh error and unavailable data.
   On read failure, remove actionable counts and show Allowance unavailable with an
   explicit retry; do not substitute zero. Preserve entered query/location. Apply
   LG-006 real/enveloped 401/403/session policy without replaying a POST. A run's
   own quota refusal remains visible independently of the allowance read.
6. **R6 - Lifetime.** Key response state by captured active organization and request
   generation. On switch, sign-out, permission invalidation or leaving the form,
   cancel reads, invalidate generation and discard counts. Ignore late/mismatched
   OrganizationId responses. Refresh never changes the form or submits a rerun.
   Keep allowance and live provider data in memory only.
7. **R7 - Presentation.** Label Refresh allowance independently from Run search.
   Loading and errors have text, field changes remain keyboard-operable, and a single
   polite status region announces refresh completion. No repeated announcements
   while typing; no secrets, billing balance or global source counts in the view.
   Use Reserved attempts: X of Y, Remaining: Z, Daily reset: ... UTC and Snapshot
   only; availability is checked when you run. Place the panel beside run controls.
8. **R8 - Proxy.** Add exactly GET `/api/searches/allowance` to the `leadgensearch`
   cluster with the existing caller-token transform. Unknown methods/subpaths still
   hit API fallback. Preserve selective Search client timeout and no POST replay.
   Keep no-store headers through BFF responses; no service worker/browser cache.

## Out of scope

Editing quotas, refunds, org-wide usage charts, billing screens, exact global source
usage, external provider calls, altered run limits, automatic retries and new routes
for forms. Backend counter reads belong to LG-016.

## Contracts

Consume LG-016's proposed `ISearchApi.GetAllowanceAsync` and `SearchAllowanceDto`
unchanged through the existing same-origin SDK/session handler. The allowance route
has no request body or organization query. Inspect `Result.IsSuccess/StatusCode`,
not HTTP 200 alone. No Web-to-service direct client, new cookie or third-party script.

Proposed Web helper `Searches/SearchAllowanceState` owns capture key, cancellation
generation and display states; it accepts an injected reader for deterministic tests.
Integrate it with LG-007's proposed `Pages/SearchDetail.razor` in new mode, including
LG-010 prefill; do not introduce a second New search page. A post-run refresh must
invalidate any pre-run allowance read before issuing its own read; late pre-run data
cannot overwrite the post-run snapshot. Ordinary concurrent refreshes still coalesce.

## Domain

No domain, persistence, migration or stored business content. A UI read consumes no
quota; a submitted run uses the existing atomic admission path.

## Acceptance

`Kmg.Lumini.LeadGen.Web.UnitTests`:

- `Allowance_LeadOnlyContext_DoesNotRequestSnapshot` (R1)
- `Allowance_ReadOnlyNewNavigation_RedirectsWithoutFetchingFormSnapshot` (R1)
- `Allowance_CapabilityDisabled_DoesNotEnableRunFromPositiveRemaining` (R1)
- `Allowance_EntryAndExplicitRefresh_IssuesBoundedReadsWithoutSubmitting` (R2)
- `Allowance_ConcurrentRefresh_UsesSingleInFlightRead` (R2)
- `Allowance_RunReturnsOnMountedForm_RefreshesOnceWithoutReplay` (R2)
- `Allowance_RunReturnsDuringPendingRead_DiscardsPreRunSnapshot` (R2, R6)
- `Allowance_Snapshot_UsesReservedLabelsAndExplicitUtcResets` (R3)
- `Allowance_ExhaustedSnapshot_WarnsWithoutPromisingAdmission` (R4)
- `Allowance_DisabledConfiguration_DoesNotPromiseRecoveryAtReset` (R4)
- `Allowance_ReadFailure_PreservesFormAndShowsUnknownUsage` (R5)
- `Allowance_EnvelopedAuthorizationFailure_UsesSessionPolicyWithoutPostReplay` (R5)
- `Allowance_ContextChangesOrMismatchedOrganization_DiscardsResponse` (R6)
- `Allowance_RefreshCompletion_AnnouncesOnceWithoutChangingForm` (R7)

`Kmg.Lumini.LeadGen.Bff.UnitTests`:

- `AllowanceProxy_ExactGet_UsesLeadGenSearchAudienceAndNoStore` (R8)
- `AllowanceProxy_WrongMethodOrDescendant_FallsBackWithoutForwarding` (R8)

Browser verification: keyboard-only refresh, pending/error states, narrow viewport,
UTC labels, real focus and live-region behavior. Unit tests cover presentation decisions;
browser evidence covers rendered behavior, without claiming a screen-reader audit.

## Architecture docs at merge

- `05-BFF-Topology.md`: exact GET route, client state lifetime and advisory UX.
- `08-Testing-Strategy.md`: deterministic allowance helper and proxy cases.

## Plan

Implement after all declared predecessors. Keep LG-007's single SDK/session
registration and Pages/SearchDetail.razor new mode; LG-010 prefill is the same form.
SearchAllowanceState owns bounded reads, generation invalidation and presentation
decisions. The view composes LG-011 capability state; counts never decide permission.

BFF routing and the pure Web helper are separate files and can be implemented together;
the form integration follows both. Each task builds and runs its assigned unit tests
and RepoLint. No migration or SDK wire change; deploy LG-016 API before the BFF/Web
route. Final review runs the Acceptance browser checks, without using LG-019 as an
unimplemented prerequisite.

### Pre-code review (2026-11-04)

Independent spec-reviewer: ready for planning, no verified findings. Product-owner
confirmed explicit refresh, UTC/copy/placement and advisory submission semantics.
Main-agent correction invalidates a pending pre-run snapshot before post-run refresh.
The tests below own that race explicitly; no rendered browser behavior was tested
by this review.

Tech-lead confirmed the amended state/proxy design. Final independent plan-audit:
ready; every named Acceptance case has one task owner.

## Tasks

Wave 1: 1, 2 - Wave 2: 3

- [x] 1. **Allow exactly the allowance GET through the BFF.**
  Extend appsettings.json's method/path allowlist and ProxyRoutesTests expectations. Preserve caller audience, no-store forwarding, fallback and existing selective timeout. Verify actual forwarded headers at final integration review; pure unit tests assert route/configuration decisions.
  Tests/cases shipped:
  - `AllowanceProxy_ExactGet_UsesLeadGenSearchAudienceAndNoStore`
  - `AllowanceProxy_WrongMethodOrDescendant_FallsBackWithoutForwarding`
  Depends on: none

- [x] 2. **Implement the allowance state and presentation decisions.**
  Add Searches/SearchAllowanceState and pure formatting/availability decisions over the existing SDK contract. Own capture keys, cancellation, coalescing, pre/post-run generations, failure policy and one completion announcement. Use injected readers, no rendered-browser assertions in unit tests.
  Tests/cases shipped:
  - `Allowance_LeadOnlyContext_DoesNotRequestSnapshot`
  - `Allowance_ReadOnlyNewNavigation_RedirectsWithoutFetchingFormSnapshot`
  - `Allowance_CapabilityDisabled_DoesNotEnableRunFromPositiveRemaining`
  - `Allowance_EntryAndExplicitRefresh_IssuesBoundedReadsWithoutSubmitting`
  - `Allowance_ConcurrentRefresh_UsesSingleInFlightRead`
  - `Allowance_RunReturnsOnMountedForm_RefreshesOnceWithoutReplay`
  - `Allowance_RunReturnsDuringPendingRead_DiscardsPreRunSnapshot`
  - `Allowance_Snapshot_UsesReservedLabelsAndExplicitUtcResets`
  - `Allowance_ExhaustedSnapshot_WarnsWithoutPromisingAdmission`
  - `Allowance_DisabledConfiguration_DoesNotPromiseRecoveryAtReset`
  - `Allowance_ReadFailure_PreservesFormAndShowsUnknownUsage`
  - `Allowance_EnvelopedAuthorizationFailure_UsesSessionPolicyWithoutPostReplay`
  - `Allowance_ContextChangesOrMismatchedOrganization_DiscardsResponse`
  - `Allowance_RefreshCompletion_AnnouncesOnceWithoutChangingForm`
  Depends on: none

- [x] 3. **Render allowance on the existing New search form.**
  Wire task 2's helper and a focused allowance component into Pages/SearchDetail.razor new mode and LG-010 prefill. Connect actual run completion, disposal/auth/context signals and labeled refresh/status markup without changing form inputs or replaying writes. Reuse task 2 decision coverage; final review proves keyboard/live-region/narrow-viewport behavior. Update listed architecture sections and index at close-out.
  Depends on: 1, 2

## Review

Round 1, security-reviewer (range 9281b29e..f5520169): PASS, no findings. Not reviewed:
code, ui, ux (review=none, owner's default). Not run: the Acceptance browser checks
(keyboard-only refresh, pending/error states, narrow viewport, UTC labels, focus and
live-region behaviour) and the forwarded-header check on a running BFF; static review only.
Implementation choices the spec left open, accepted by the integrator: a current-generation
answer for another organization shows Allowance unavailable; the entry read is not
announced, each later refresh announces once; a new read clears the old counts; after a
context or grant change nothing is read until Refresh allowance; a run that opens its
detail does not re-read; a 401/403 read refreshes auth once per read.

## Open questions

- Warn without disabling submission solely from the snapshot? Confirmed default by
  product-owner, 2026-11-04; current capability/grant checks remain authoritative.
- Copy/placement? UTC labels, explicit refresh and the R7 copy beside run controls -
  confirmed default by product-owner, 2026-11-04; follow LG-007's eventual layout.
