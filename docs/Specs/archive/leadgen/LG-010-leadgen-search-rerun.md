# LG-010 - LeadGen search rerun

- **Status:** Implemented
- **Code readiness:** Reviewed 2026-11-03 by independent spec-reviewer and tech-lead; no unresolved design findings. Implement declared predecessors first.
- **Draft review:** Ready for `/plan` (2026-11-03); spec-reviewer and independent technical review found no open findings.
- **Tier:** 1
- **Services:** LeadGen.Web
- **Depends on:** LG-007; LG-006 supplies existing auth/context behavior
- **Architecture docs:** docs/Architecture/05-BFF-Topology.md, docs/Architecture/09-Persistence-and-CQRS.md, docs/Architecture/11-Authentication-and-Authorization.md, docs/Architecture/08-Testing-Strategy.md

Tier 1: a frontend-only prefill flow reuses existing SDK calls and permission checks;
it adds no auth policy, backend route, persistence shape or deployment dependency.

## Problem

UF-06 and FR-SEARCH-06 require a fresh search from prior parameters; LG-DEC-03 places
rerun in a later 1.0 slice. LG-007 deliberately provides no rerun control. The existing
`ISearchApi.GetByIdAsync` supplies Query/Location, and `RunAsync` creates a new immutable
Search, but there is no authorized prefill/navigation flow connecting them.

LG-007's Search pages remain Draft dependencies. Historical detail can be reachable
outside the active organization, so copying its ownership into a create would conflict
with active-organization creation even though copying editable parameters is useful.

## Outcome

1. **R1 - Entry.** A readable Search detail offers Rerun only with Search Write in the
   current context. It opens `/searches/new?fromSearch={id}` without posting anything.
   Read-only users keep the existing detail and no rerun control.
2. **R2 - Authorized prefill.** Opening or reloading that URL fetches the source through
   GetByIdAsync, including ordinary by-ID authorization. Accept only a valid GUID;
   loading/malformed/denied/missing source never triggers a run. Show a retryable or
   generic inaccessible state and an explicit plain New search exit.
3. **R3 - Parameters.** Populate Query/Location only from the authorized stored DTO, not
   old live results or URL text. Disable form editing until prefill finishes; afterward
   both values are editable and use LG-007's normal validation. Failed prefill does not
   silently turn into a runnable empty/default search.
   Preserve LG-007 R18's country/region guidance, provider-interpretation disclaimer and
   editable entered location; reuse is not geographic resolution (LG-DEC-20).
4. **R4 - Ownership.** Clearly identify the active organization as the new run's owner,
   including when source ownership differs. A reachable historical Search can seed a
   run in the active organization; do not switch context or copy Source.OrganizationId.
   The form's explicit Run action is the confirmation, without a second dialog.
5. **R5 - New run.** Explicit submission calls the existing RunSearchCommand with current
   edited Query/Location and OrganizationId=null. It creates a fresh Search under current
   limits; the source's ID/results/status/times are never updated or copied as new results.
6. **R6 - Context lifetime.** Prefill holds source ID, captured active organization and
   request generation in view memory. Ignore stale responses and clear the form/provenance
   on navigation, switch, sign-out or auth-context invalidation. A successful switch uses
   LG-006's reload; retaining the URL can re-authorize prefill, never submit automatically.
7. **R7 - Retry and results.** Reuse LG-007's duplicate-submit prevention, timeout, Result
   error handling, quota behavior and transient result/detail transition unchanged. No
   automatic run after prefill, GET retry, session recovery, lost POST response or switch.
   Unknown POST outcome offers history and an explicit later new attempt, not replay.
8. **R8 - Presentation.** Use the existing English Search form and accessible
   loading/error/focus behavior. The prefill source and target organization are visible
   as context; no old company content enters browser storage, logs or query parameters.

## Out of scope

- New backend rerun endpoint, server job, parent-search linkage, new quota or deduplication semantics.
- Re-fetching historical company details, copying results, automatic schedules and bulk rerun.
- Geocoding/disambiguation, changed provider storage/display policy or export.
- Lead saving and Lead navigation/readiness changes: LG-008/009. LG-010 needs no Lead permission.

## Contracts

No SDK command, DTO, enum, endpoint, BFF route or database change. The new client route
parameter is `fromSearch`, a GUID only. It is a lookup request, not permission or POST
intent. The existing `/api/searches/{id}` GET and `/api/searches` POST remain authoritative.

Extend proposed `Pages/SearchDetail.razor` and `Searches/SearchForm` from LG-007 with a
testable `SearchRerunPrefill` helper for source loading/generation/provenance. The new
form reads its mode from navigation as Platform entity pages do, so transitions between
plain New and prefilled New cannot retain another source's state. Reuse the configured
ISearchApi/session handler and SearchRunState; add no second SDK registration or retry.

Rerun is parameter reuse, not cross-organization Lead saving: LG-008/009's same-source-
organization save restriction does not apply to this explicit new run (LG-DEC-15).
Search Read over the source is decided by its existing by-ID gate, and Search Write over
the target by the existing run gate. Do not invent a multi-permission backend command.

## Domain

No new aggregate, event, message or migration. Search remains immutable and quotas count
the new run normally (Architecture 09, *LeadGen searches*). Source query/location are
stored metadata already returned by its DTO; historical provider place content is not
needed. A source removed or moved out of reach before prefill resolves gives the current
generic refusal behavior; original history remains unchanged by attempts to rerun.

## Acceptance

`Kmg.Lumini.LeadGen.Web.UnitTests`:

- SearchRerun_ReadOnlyOrWriteCaller_ExposesOnlyPermittedEntry (R1)
- SearchRerun_EntryNavigation_DoesNotPost (R1)
- SearchRerunPrefill_ValidSource_UsesAuthorizedStoredParametersOnly (R2,R3)
- SearchRerunPrefill_MalformedDeniedMissingOrFailedSource_CannotSubmitAndOffersExit (R2)
- SearchRerunPrefill_LoadingThenReady_PreventsEarlyEditingAndAllowsValidatedChanges (R3)
- SearchRerun_ForeignReachableSource_DisplaysActiveOwnerWithoutSwitching (R4)
- SearchRerun_ExplicitSubmit_UsesEditedInputsWithoutHistoricalIdOrOrganization (R5)
- SearchRerun_StateChangedBeforeLoadCompletes_RejectsStalePrefill (R6)
- SearchRerun_PlainNewOrDifferentSource_ClearsPriorProvenanceAndInputs (R6)
- SearchRerun_ReloadOrSwitch_ReauthorizesWithoutSubmitting (R6,R7)
- SearchRerun_RecoveryOrRepeatedActivation_NeverAutomaticallyReplaysPost (R7)
- SearchRerun_Presentation_ExposesAccessibleSourceTargetAndLoadingState (R8)
- SearchRerunPrefill_LocationLoaded_PreservesEditableUnresolvedGeographyGuidance (R3)

Retain LG-007's run validation/quota/response tests rather than re-listing them. Unit
tests use controlled SDK responses and completion order, without a provider or browser.
At implementation, browser-check direct/reloaded prefill, edited parameters, a cross-
organization source, switch during load, permission loss, and completed/partial/failed
new runs. Verify the old detail is unchanged and refresh never submits (R1-R8).

## Architecture docs at merge

- `05-BFF-Topology.md`: Rerun entry, authorized form prefill, explicit submission and active-owner messaging.
- `09-Persistence-and-CQRS.md`: clarify reuse of stored parameters with no historical mutation or schema change.
- `11-Authentication-and-Authorization.md`: existing source-read/target-write gates remain distinct.
- `08-Testing-Strategy.md`: prefill/context-generation cases and browser verification.

## Plan

Implement after LG-007. Add the authorized prefill helper and wire it into the
same Search new/detail flow as one coherent commit: splitting the helper from its callers
would add a purely sequential start with no independent implementation seam.

No SDK, API, migration or deployment change. Preserve generation invalidation, explicit
Run and the existing free-text geography guidance; retain LG-007's run/quota tests.
Build Web, run its assigned tests and RepoLint, then perform Acceptance's browser checks
during implementation review. LG-011 availability rules apply when that slice is present.

### Pre-code review (2026-11-03)

Independent spec-reviewer and tech-lead reviewed the design and current-code seams;
plan-audit checked task buildability and integration dependencies. The main agent
verified and applied the findings; the narrow recheck confirmed the graph repairs.

No blocking, major or minor finding remained for this spec.

Verdict: ready for implementation after the declared predecessor specs. No production
code has been written or tested by this review; task gates and release checks still apply.

## Tasks

Wave 1: 1.

Each unchecked item is one buildable commit with its tests, registered files and
required index updates. Named tests belong to the projects listed in Acceptance;
each acceptance name is assigned exactly once below. A task with no new named
case runs the existing/preceding tests for the behavior it integrates.

- [x] 1. **Add authorized Search rerun prefill and explicit submission.**
  Add Searches/SearchRerunPrefill and extend SearchForm/SearchDetail for the fromSearch GUID route parameter, read-only loading, authorized editable inputs and source/active-target labels. Clear provenance on route/context changes; never post on navigation, reload or recovery. Ship all acceptance cases in the Web test project.
  Tests shipped:
  - `SearchRerun_ReadOnlyOrWriteCaller_ExposesOnlyPermittedEntry`
  - `SearchRerun_EntryNavigation_DoesNotPost`
  - `SearchRerunPrefill_ValidSource_UsesAuthorizedStoredParametersOnly`
  - `SearchRerunPrefill_MalformedDeniedMissingOrFailedSource_CannotSubmitAndOffersExit`
  - `SearchRerunPrefill_LoadingThenReady_PreventsEarlyEditingAndAllowsValidatedChanges`
  - `SearchRerun_ForeignReachableSource_DisplaysActiveOwnerWithoutSwitching`
  - `SearchRerun_ExplicitSubmit_UsesEditedInputsWithoutHistoricalIdOrOrganization`
  - `SearchRerun_StateChangedBeforeLoadCompletes_RejectsStalePrefill`
  - `SearchRerun_PlainNewOrDifferentSource_ClearsPriorProvenanceAndInputs`
  - `SearchRerun_ReloadOrSwitch_ReauthorizesWithoutSubmitting`
  - `SearchRerun_RecoveryOrRepeatedActivation_NeverAutomaticallyReplaysPost`
  - `SearchRerun_Presentation_ExposesAccessibleSourceTargetAndLoadingState`
  - `SearchRerunPrefill_LocationLoaded_PreservesEditableUnresolvedGeographyGuidance`
  Depends on: none

## Review

Not reviewed: review=none (owner's default)

## Open questions

- UX flow? Authorized prefill followed by explicit Run, with editable parameters - default proposed by product-owner, LG-DEC-15; existing form provides confirmation.
- Different source organization? Allow a readable source to seed the active organization's new run and label the target - default proposed by product-owner; no silent ownership copy.
- Backend contract? No rerun endpoint or lineage column - decided by tech-lead; current GetById/Run already supply the required flow.
- Geography/provider scope? Reuse LG-007's free-text scoped exception and reference-only baseline; LG-011 governs later provider enablement - LG-DEC-16/20 and confirmed predecessor rules; rerun adds no resolver, display permission or richer retention.
