# LG-027 - LeadGen organization switcher lifecycle

- **Status:** Implemented
- **Tier:** 2 - organization context/auth presentation lifecycle is auth-adjacent.
- **Services:** LeadGen.Web
- **Depends on:** LG-026
- **Architecture docs:** docs/Architecture/05-BFF-Topology.md; docs/Architecture/08-Testing-Strategy.md

## Problem

`Organizations/OrganizationSwitcher.razor` cancels its debounce but leaves old
`OrganizationSearch`/`TreeModel` event subscriptions attached when closing/reopening.
`OnAuthChanged` only renders: losing switch eligibility need not invalidate the
open picker. During the 300 ms delay a nonblank changed field still displays and
can choose hits for the old term. `OrganizationSearch.SearchAsync` already rejects
older completed generations, but cancellation can escape with `IsLoading=true`.
This concerns existing organization navigation, not LG-007..018 search state.

## Outcome

1. **R1 - Opening lifetime.** Each open creates fresh tree/search state, capturing
   active organization. Close, disposal, lost `CanSwitchOrganization` or a changed
   active organization immediately cancel/invalidate reads, detach subscriptions,
   clear hits/DOM references/messages and release debounce resources. Late callbacks
   cannot repaint or reopen another picker. Reopening still reveals active context.
2. **R2 - Input intent.** Every input immediately clears obsolete hits/focus/errors
   before the debounce; blank/short input keeps existing tree/minimum-length UI.
   Only the latest still-open eligible term sends after 300 ms. Old completions
   cannot restore stale hits or choose an organization while a new term waits.
3. **R3 - Search cancellation.** `OrganizationSearch` treats cancellation as control
   flow: no error, no stuck loading, no obsolete final notification. Preserve its
   existing minimum trimmed length 2, case-preserving query and keyboard semantics.
4. **R4 - Navigation boundary.** Validate picker opening/term identity immediately
   before dispatching a chosen hit. Existing `switching` single-flight and
   `OrganizationNavigation.AfterSwitch` semantics remain: an accepted switch forces
   reload even if the dialog closed after dispatch, because the server context moved.
   A late refused result cannot place a message in a newer or closed opening. Never
   retry a context write automatically or claim cancellation rolled it back.
5. **R5 - Interop cleanup.** Release hit navigation-key listeners and obsolete
   element references when the list/opening disappears; disposal is idempotent.
   Existing active-organization broadcast and auth/token policy are unchanged.

## Out of scope

New organization APIs, permission policy, broadcasts, debounce tuning, alternate
organization UI and Platform's copied switcher. Shared tree isolation is LG-026;
shared modal interop lifecycle is LG-030 and is independent of this controller.

## Contracts

No SDK/endpoints or bearer changes. Existing `OrganizationSearch.SearchAsync`,
`Clear`, events and `OrganizationNavigation.AfterSwitch` retain signatures.
Add `Organizations/OrganizationSwitcherState.cs` as a testable client controller:
constructor `IUserApi`; `OpenAsync(Guid? activeOrganizationId, CancellationToken)`;
`UpdateTerm(string? term)` returns a revision `int` and immediately clears old hits;
`SearchAsync(int revision, CancellationToken)` sends only if revision/opening current;
`Close()`; `IsCurrent(int revision)`; read-only `Tree`, `Search`, `IsOpen`, `Revision`
and `Changed`; `IDisposable` closes/unsubscribes. Own one opening cancellation source;
new opens dispose the old one. Component owns the 300 ms delay and auth/switch/reload
callbacks, captures controller revision for results, and rejects obsolete choice.
Use LG-026 `TreeModel.Invalidate()` when closing. No timer/JS inside controller.
The controller exposes `OpeningRevision` separately from per-term `Revision` and
`TryChoose(int openingRevision, int termRevision, Guid organizationId, bool eligible)`
returning new immutable `OrganizationSwitchAttempt?` (OpeningRevision,
TermRevision, OrganizationId). It returns null unless opening/term are current,
eligibility is true, and the ID is in current hits or current loaded tree. The
component passes live Auth.CanSwitchOrganization and enforces its existing switching
guard before calling. `CompleteSwitch(OrganizationSwitchAttempt, SwitchResult)` returns
`SwitchFollowUp?`: moved always Reload; a current-opening refusal delegates to existing
AfterSwitch; obsolete/closed refusal returns null (ignore, never close a newer picker).
Tests call these methods directly; messages only apply for current ShowMessage.

## Domain

No persistence/migration. Server active organization remains authoritative; client
cancellation cannot undo an accepted switch.

## Acceptance

`Kmg.Lumini.LeadGen.Web.UnitTests`:
- OpenAsync_CloseAndReopen_DetachesAndIgnoresPreviousOpening (R1)
- Close_PendingTreeOrSearch_ClearsAllPickerState (R1)
- UpdateTerm_BeforeDebounce_ClearsOldHitsAndChoice (R2)
- SearchAsync_ObsoleteRevisionOrClosed_SendsNothing (R2)
- SearchAsync_CurrentCancellation_EndsLoadingWithoutError (R3)
- SearchAsync_ObsoleteCancellation_DoesNotNotifyCurrentView (R3)
- Choose_ObsoleteHitOrLostEligibility_SendsNoSwitch (R1,R4)
- SwitchCompleted_AcceptedAfterClose_StillRequiresReload (R4)
- SwitchCompleted_RefusedAfterReopen_DoesNotShowOldMessage (R4)
- Dispose_RepeatedAndOldCallbacks_LeavesNoSubscriptionsOrReferences (R1,R5)

Tests cover controller/decision behavior with scripted IUserApi, completed tasks and
controlled completions, no real clock/HTTP. Final browser review verifies immediate
old-hit disappearance, keyboard behavior, listener cleanup and accepted-switch reload.

## Architecture docs at merge

- `05-BFF-Topology.md`, LeadGen frontend: picker intent/lifetime and switch completion rules.
- `08-Testing-Strategy.md`, LeadGen.Web: controller cleanup and cancelled search tests.

## Plan

Implement LG-026 first. One task owns controller, current component wiring and search cancellation because those paths share opening lifetime. LG-030 is independently useful but not required to compile.

No migration, published SDK change or deployment-order requirement. Files: OrganizationSwitcherState, OrganizationSwitcher.razor, OrganizationSearch and their tests.
Use existing xUnit v3/NSubstitute/Shouldly; no new test packages.

## Tasks

Wave 1: 1. One commit, bounded to at most twelve files and 1500 changed lines.

- [x] 1. Implement picker ownership and captured choice/completion decisions, immediate input invalidation, search cancellation and component cleanup in one coherent controller integration commit. Ship every acceptance test: `OpenAsync_CloseAndReopen_DetachesAndIgnoresPreviousOpening`, `Close_PendingTreeOrSearch_ClearsAllPickerState`, `UpdateTerm_BeforeDebounce_ClearsOldHitsAndChoice`, `SearchAsync_ObsoleteRevisionOrClosed_SendsNothing`, `SearchAsync_CurrentCancellation_EndsLoadingWithoutError`, `SearchAsync_ObsoleteCancellation_DoesNotNotifyCurrentView`, `Choose_ObsoleteHitOrLostEligibility_SendsNoSwitch`, `SwitchCompleted_AcceptedAfterClose_StillRequiresReload`, `SwitchCompleted_RefusedAfterReopen_DoesNotShowOldMessage`, `Dispose_RepeatedAndOldCallbacks_LeavesNoSubscriptionsOrReferences`. Build LeadGen.Web and run Kmg.Lumini.LeadGen.Web.UnitTests; update stated architecture sections and docs index at close-out. Final review owns browser checks. Depends on: none

## Review

Not reviewed: review=none (owner's default)

## Open questions

- Controller and completion seams? DECIDED by independent tech-lead (root, 2026-11-04): explicit captured choice/completion decisions make stale handling testable while preserving accepted-switch reload.
