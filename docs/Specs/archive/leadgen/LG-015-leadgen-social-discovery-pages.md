# LG-015 - LeadGen social profile discovery UI

- **Status:** Implemented
- **Code readiness:** Reviewed 2026-11-03 by independent spec-reviewer and tech-lead; no unresolved design findings. Implement declared predecessors first.
- **Tier:** 2
- **Services:** LeadGen.Web, LeadGen.Bff
- **Depends on:** LG-006, LG-007, LG-009, LG-011, LG-012, LG-013, LG-014 (full implementation sequence)
- **Architecture docs:** docs/Architecture/03-SDK-and-Contracts.md, docs/Architecture/05-BFF-Topology.md, docs/Architecture/08-Testing-Strategy.md, docs/Architecture/11-Authentication-and-Authorization.md

Tier 2: consuming the new SDK operation adds a BFF proxy route and carries scoped
authenticated external-work intent across Web, BFF and LeadGenSearch.

## Problem

LG-013's inline business view has no discovery action; reference-only Lead pages cannot
show website/social data. LG-014 proposes a synchronous, bounded homepage-inspection
contract, not a persistent enrichment job. Without explicit UI lifetime and uncertainty
rules, a returned candidate could be mistaken for an official profile, a cancelled POST
could be replayed after auth recovery, or another organization's result could render.

## Outcome

1. **R1 - Entry and availability.** Place Discover social links in LG-013's expanded live
   business section. Require Search Read, Search Write, owning Search organization equal
   active organization, a supplied safe HTTPS website input and effective
   CanDiscoverSocialProfiles from LG-014. Explain unavailable permission, missing/unsafe
   website or disabled feature without pretending profiles are absent. A listed capability
   does not promise that this particular website origin is permitted. History/reference-only
   Search and Lead pages have no discovery action or fabricated social fields.
2. **R2 - Explicit request.** Tell the user that only the website homepage is checked and
   found links/website association are not verified. On explicit activation, send Search ID,
   original Rank and the live DTO's WebsiteUrl through the existing `ISearchApi`; do not
   expose a free-form URL editor. At most one browser discovery request is active across
   the Search. Disable duplicate starts while it runs. No automatic run, batch, polling,
   queued-job claim, provider Details call or retry after session/transport recovery.
3. **R3 - States.** Show all four platforms in LG-014's order. Initial state is Not checked;
   while a request runs, use client Pending and a textual Checking homepage indicator.
   A completed response uses each platform's Found/NotFound status; a failed inspection
   shows Failed with its safe reason, while missing/disabled/unlisted/robots-refused input
   shows Not checked with its distinct explanation. NotFound copy says No link found on
   the checked homepage, never No account. No percentages, inferred coverage or verified
   badge. Undefined/malformed DTO outcomes are an unavailable/error state, not absence.
4. **R4 - Candidate presentation.** Label every candidate Link found - not verified.
   Display supported platform, safe candidate URL, inspected homepage and CheckedAt when
   supplied by a completed response; explain website association is also unverified.
   Keep discovery provenance separate from LG-011's Google credit. Only validated absolute
   HTTPS candidates on LG-014's approved hosts/path shapes become new-tab links with
   `noopener noreferrer`; unexpected/unsafe DTO links remain unavailable, not clickable.
   Show truncation as a bounded list, not a total profile count. No iframe, remote icon,
   profile/avatar request, social widget or third-party script.
5. **R5 - Lifetime and cancellation.** Key state by Search ID, Rank, captured active
   organization, website input and request generation. Keep completed observations only
   in the current live Search view; toggling inline details does not persist anything.
   Closing/changing the expanded row cancels an outstanding attempt, increments generation
   and returns unfinished platform states to Not checked, while completed results may
   remain in that Search's memory. A new explicit attempt replaces that row's previous
   observations. Leaving Search detail, new run, reload, sign-out, permission invalidation
   or organization switch clears everything. Ignore late responses after invalidation;
   cancellation does not prove the server made no website request.
6. **R6 - Errors and retry.** Inspect Result.IsSuccess/StatusCode, not HTTP 200 alone.
   Follow LG-006 session handling for real 401, 403 and network failures; refresh auth/
   permissions without replaying POST. By-ID refusal is generic; keep safe 400 validation,
   409 admission/retry-later messages, and LG-014's typed outcome reasons. Transport loss
   shows an unknown attempt outcome and offers an explicit later Retry only when entry
   conditions still hold. A retry starts a new request; no refresh/navigation replay.
7. **R7 - Independent saving.** Discovery never disables an otherwise permitted Save as
   lead control. Invoke LG-009 unchanged with stored Search/rank proof; do not include
   social URLs, homepage, timestamps or candidate text in a Lead/note. Save success or
   AlreadySaved opens the existing reference-only Lead detail. Discovery is not a save
   prerequisite, even while Pending, Failed, NotChecked or unsupported.
8. **R8 - Optional social filters.** If LG-012 is present and live transformations are
   permitted, add independent per-platform state filters: Any, Link found, No link found
   on checked homepage, Not checked, Checking and Failed. Default Any; combine with other
   filters using AND. Untouched/disabled origins map to Not checked, never NotFound.
   Recompute from current transient observations without changing Rank/selection. If a
   state change hides the expanded row, LG-013 closes it and R5 cancels unfinished work.
   No backend, history or saved-Lead social filters are introduced.
9. **R9 - Presentation.** Use keyboard-operable Discover/Cancel/Retry controls, accessible
   pending/outcome announcements and text labels for all statuses. Preserve focus through
   response updates; Close follows LG-013. Keep source/uncertainty text visible on narrow
   layouts, and do not replace missing fields with icons alone. No discovery input/result
   in URLs, browser storage, logs, analytics or cached responses.
10. **R10 - Proxy boundary.** Add only the exact POST in Contracts. BFF consumes the opaque
    session bearer and substitutes the existing service-audience caller token; no session
    token leaves it. Preserve no-store on discovery responses. No client/BFF direct request
    to arbitrary websites, wildcard proxy, new audience, cookie, CSP expansion or credential
    replay. API authorization and LG-014 network/source gates remain authoritative.

## Out of scope

- Saved social profiles, automatic identity verification, editing URL candidates, manual
  website input, social platforms beyond LG-014, background/bulk refresh or notifications.
- Enriched Lead cards, business-content cache/export, webpage embedding or social API SDKs.
- Backend permission/admission/network semantics beyond consuming LG-014.

## Contracts

Consume LG-014's proposed `ISearchApi.DiscoverSocialProfilesAsync` and SDK DTOs unchanged.
Keep LG-007's single Search SDK registration/session handler and 210-second Search
client timeout; LG-014's 10-second server deadline bounds website work. Add no separate
raw HttpClient, duplicated JSON models or GET mutation endpoint.

Extend LG-006's proposed BFF allowlist:

| Method | Path | Cluster / destination |
| --- | --- | --- |
| POST | `/api/searches/{id:guid}/results/{rank:int}/social-discovery` | `leadgensearch` / `http://leadgensearchapi` |

Audience remains `lumini:leadgensearch`. Other verbs/paths cannot forward and keep the
existing non-HTML API fallback. Enforce no-store on this exact operation's responses,
including safe errors. No new deployment secret or backend project reference is added.
The API's pre-binding query-string rejection from LG-014 remains in force; Web sends
WebsiteUrl only in JSON, never as a query parameter. Configure request/client/proxy
diagnostics and deployed access logging so query strings, website request bodies and
outbound website URLs are not recorded, including rejected requests.

Proposed Web helpers under `Searches/SocialDiscovery/`: `SocialDiscoveryState`
(generation/context/one-request coordinator), `SocialDiscoveryMessages` (typed reason
mapping), `SocialCandidateLinks` (defensive link validation), and `SocialStatusFilter`
(optional LG-012 integration). Proposed `SocialDiscoveryPanel.razor` renders those
decisions inside LG-013's `BusinessResultDetails.razor`. Keep state in the Search view,
not an app-global cache or a saved Lead model. Auth/navigation invalidation comes from
LG-006/007; do not establish another session/context authority.

## Domain

No aggregate, migration, event or persistent job. Pending is a view state around a
single synchronous POST. Browser cancellation/unknown response is not a persisted
operation status. Source proof, active-organization check and anonymous bounded fetch
remain LG-014's server responsibilities. LG-DEC-06/09/13/19 continue to apply.

## Acceptance

`Kmg.Lumini.LeadGen.Web.UnitTests`:

- SocialDiscoveryState_PermissionsCapabilityWebsiteOrContextMissing_ExplainsUnavailableEntry (R1)
- SocialDiscoveryState_ExplicitStart_UsesOriginalSearchRankAndLiveWebsiteOnly (R2)
- SocialDiscoveryState_DuplicateOrSecondBusinessStart_AllowsOnlyOneInFlight (R2)
- SocialDiscoveryState_CompletedFailedOrNotChecked_MapsAllPlatformsWithoutAbsenceClaims (R3)
- SocialDiscoveryState_UnknownOutcomeOrPlatform_UsesUnavailableState (R3)
- SocialCandidateLinks_UnexpectedHostUnsafeSchemeOrPath_DoesNotCreateClickableLink (R4)
- SocialDiscoveryMessages_CandidateProvenanceAndTruncation_AlwaysLabelsUnverifiedScope (R4)
- SocialDiscoveryState_RowClosedOrChanged_CancelsAndIgnoresLateGeneration (R5)
- SocialDiscoveryState_CompletedRowReopenedWithinSearch_KeepsOnlyTransientObservation (R5)
- SocialDiscoveryState_DepartureSwitchReloadOrPermissionLoss_ClearsEveryObservation (R5)
- SocialDiscoveryState_AuthFailureUnknownTransportOrAdmissionLimit_DoesNotReplayPost (R6)
- SocialDiscoveryState_ExplicitRetry_RequiresCurrentEntryConditionsAndFreshGeneration (R6)
- SocialDiscoveryState_AllOutcomeStates_LeavesReferenceSaveIndependent (R7)
- SocialStatusFilter_NotCheckedPendingFoundNotFoundOrFailed_PreservesDistinctPredicates (R8)
- SocialStatusFilter_CombinedFilterHidesExpandedRow_PreservesSelectionAndCancelsPending (R5,R8)
- SocialDiscoveryState_PresentationUpdates_ExposesTextStatusWithoutNavigationOrStorage (R9)

`Kmg.Lumini.LeadGen.Bff.UnitTests`:

- ProxyRoutes_SocialDiscovery_OnlyExactPostCanForward (R10)
- ProxyRoutes_SocialDiscovery_ReplacesSessionBearerWithExistingAudienceToken (R10)
- ProxyRoutes_SocialDiscoveryResponse_PreservesNoStoreOnSuccessAndError (R10)

Tests are pure helpers/scripted SDK responses and existing BFF route decisions, without
Razor rendering or website access. At implementation, browser-check all statuses,
disabled origins, explicit retry/cancel, close/filter/switch during POST, late responses,
keyboard/focus/mobile presentation, attribution separation, Save during failure/pending,
and no token/URL leakage in browser persistence or network destinations (R1-R10).

## Architecture docs at merge

- `03-SDK-and-Contracts.md`: consumer uses the existing typed Search resource.
- `05-BFF-Topology.md`: exact discovery proxy route, inline panel and transient lifecycle.
- `08-Testing-Strategy.md`: coordinator, status-filter, defensive-link and proxy cases.
- `11-Authentication-and-Authorization.md`: visible Search Write control versus independent Lead permissions and authoritative server checks.

## Plan

Implement after LG-006/007/009/011/012/013/014 for full save/filter acceptance. Build the
exact BFF route and pure view coordinator in parallel, then integrate the panel. Ship
the conditional social-filter controls over LG-012 in the same spec; do not defer their
assigned acceptance. The core panel does not require transform capability at runtime.
Task 3 owns SearchDetail/BusinessResultDetails integration and task 4 follows it when
changing the same view, so closing a filtered row reliably cancels pending work.

No migration or new SDK wire contract: consume LG-014, deploying that API before this
Web. Use the one configured Search client and existing audience; no browser website fetch.
Independent spec/technical review is complete (recorded below). Capability/permission
checks and allowed-origin evidence remain deployment gates, with discovery disabled
until satisfied. Every task builds/runs assigned Web/BFF tests plus RepoLint; final
browser checks cover late responses, save independence, keyboard/mobile and no URL leaks.

### Pre-code review (2026-11-03)

Independent spec-reviewer and tech-lead reviewed the design and current-code seams;
plan-audit checked task buildability and integration dependencies. The main agent
verified and applied the findings; the narrow recheck confirmed the graph repairs.

| Finding | Raised by | Accepted correction |
| --- | --- | --- |
| TL-3 / PA-4 | tech-lead, plan-audit | Require LG-012 for full implementation and ship both social-filter cases before close-out; transform capability remains optional at runtime. |

Verdict: ready for implementation after the declared predecessor specs. No production
code has been written or tested by this review; task gates and release checks still apply.

## Tasks

Wave 1: 1, 2 - Wave 2: 3 - Wave 3: 4.

Each unchecked item is one buildable commit with its tests, registered files and
required index updates. Named tests belong to the projects listed in Acceptance;
each acceptance name is assigned exactly once below. A task with no new named
case runs the existing/preceding tests for the behavior it integrates.

- [x] 1. **Allow only the exact no-store discovery POST at the BFF.**
  Extend the existing appsettings proxy table and response/diagnostic configuration for the exact route, retaining caller-token substitution and existing audience. Preserve no-store for success/errors and exclude query/body/website details from diagnostics and deployed access logs.
  Tests shipped:
  - `ProxyRoutes_SocialDiscovery_OnlyExactPostCanForward`
  - `ProxyRoutes_SocialDiscovery_ReplacesSessionBearerWithExistingAudienceToken`
  - `ProxyRoutes_SocialDiscoveryResponse_PreservesNoStoreOnSuccessAndError`
  Depends on: none

- [x] 2. **Implement transient single-request discovery decisions.**
  Add SocialDiscoveryState, SocialDiscoveryMessages and SocialCandidateLinks with captured context/generation, defensive DTO validation, all-platform typed states, safe candidate links and explicit retry rules. Keep the coordinator independent of Razor and optional filters, with separate tests.
  Tests shipped:
  - `SocialDiscoveryState_PermissionsCapabilityWebsiteOrContextMissing_ExplainsUnavailableEntry`
  - `SocialDiscoveryState_ExplicitStart_UsesOriginalSearchRankAndLiveWebsiteOnly`
  - `SocialDiscoveryState_DuplicateOrSecondBusinessStart_AllowsOnlyOneInFlight`
  - `SocialDiscoveryState_CompletedFailedOrNotChecked_MapsAllPlatformsWithoutAbsenceClaims`
  - `SocialDiscoveryState_UnknownOutcomeOrPlatform_UsesUnavailableState`
  - `SocialCandidateLinks_UnexpectedHostUnsafeSchemeOrPath_DoesNotCreateClickableLink`
  - `SocialDiscoveryMessages_CandidateProvenanceAndTruncation_AlwaysLabelsUnverifiedScope`
  - `SocialDiscoveryState_RowClosedOrChanged_CancelsAndIgnoresLateGeneration`
  - `SocialDiscoveryState_CompletedRowReopenedWithinSearch_KeepsOnlyTransientObservation`
  - `SocialDiscoveryState_DepartureSwitchReloadOrPermissionLoss_ClearsEveryObservation`
  - `SocialDiscoveryState_AuthFailureUnknownTransportOrAdmissionLimit_DoesNotReplayPost`
  - `SocialDiscoveryState_ExplicitRetry_RequiresCurrentEntryConditionsAndFreshGeneration`
  - `SocialDiscoveryState_AllOutcomeStates_LeavesReferenceSaveIndependent`
  - `SocialDiscoveryState_PresentationUpdates_ExposesTextStatusWithoutNavigationOrStorage`
  Depends on: none

- [x] 3. **Render discovery inside inline business details.**
  Add SocialDiscoveryPanel.razor inside BusinessResultDetails and connect Search view lifetime/row-close signals to task 2. Preserve completed observations only in the matching live Search, cancel unfinished work on close and clear everything on invalidation. Render text/provenance/announcements and independent LG-009 save control using existing pure decisions; no new acceptance names are duplicated here.
  Validation: build affected projects and run their existing regression tests.
  Depends on: 1, 2

- [x] 4. **Integrate optional per-platform live status filters.**
  Add SocialStatusFilter and SearchDetail projection controls over the implemented LG-012 for the distinct six client states. Preserve stable selection/rank and cancel pending inspection when filtering closes its row. Both assigned cases ship before spec close-out; transformations disabled at runtime hide only these controls, not the panel.
  Tests shipped:
  - `SocialStatusFilter_NotCheckedPendingFoundNotFoundOrFailed_PreservesDistinctPredicates`
  - `SocialStatusFilter_CombinedFilterHidesExpandedRow_PreservesSelectionAndCancelsPending`
  Depends on: 3

## Review

Security review round 1: PASS, no findings (security-reviewer).

UI/UX/code review not run: review=none (owner's default); browser checks not run.

## Open questions

- UI placement/meaning? Inline one-business explicit discovery, homepage-only absence and unverified candidates - default proposed by product-owner, LG-DEC-19; no persistent Lead enrichment.
- Permissions and scope? Search Read for viewing, Search Write and matching active source organization for starts - default proposed by product-owner and confirmed by tech-lead; save remains independent.
- Cancellation? Close cancels pending work; departure/context invalidation clears all results, never replays - default proposed by product-owner; use LG-007 generation ownership.
- Transport? Existing typed Search client and exact POST-only proxy with unchanged audience - decided by tech-lead; no browser website credentials or CSP changes.
- Optional filters? Add only when LG-012 is present and transformations are permitted; absent/pending/failed remain distinct - product-owner default, LG-DEC-17/19.
- Deployment permission? Inherit LG-011/014 source gates under LG-DEC-16; UI availability is not evidence of legal permission or website ownership.
